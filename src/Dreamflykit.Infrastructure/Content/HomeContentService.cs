using Dreamflykit.Application.Catalog.Interfaces;
using Dreamflykit.Application.Content.Interfaces;
using Dreamflykit.Application.Content.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Domain.Media;
using Dreamflykit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dreamflykit.Infrastructure.Content;

public sealed class HomeContentService : IHomeContentService
{
    private readonly DreamflykitDbContext _db;
    private readonly IMediaUrlService _urlService;
    private readonly IProductRepository _productRepository;
    private readonly IHeroSliderSettingsService _sliderSettingsService;

    public HomeContentService(
        DreamflykitDbContext db,
        IMediaUrlService urlService,
        IProductRepository productRepository,
        IHeroSliderSettingsService sliderSettingsService)
    {
        _db = db;
        _urlService = urlService;
        _productRepository = productRepository;
        _sliderSettingsService = sliderSettingsService;
    }

    public async Task<HomeContentDto> GetHomeContentAsync(CancellationToken cancellationToken = default)
    {
        var heroSection = await _db.HomepageSections
            .AsNoTracking()
            .FirstOrDefaultAsync(
                s => s.SectionKey == HomepageSectionKey.HeroBanner && s.IsActive && s.IsPublished,
                cancellationToken);

        string? heroBannerUrl = null;
        string? heroBannerAlt = null;
        var heroBannerLink = heroSection?.LinkUrl ?? "/Kits/FindMyKit";

        if (heroSection?.MediaAssetId != null)
        {
            var heroAsset = await _db.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == heroSection.MediaAssetId.Value, cancellationToken);

            if (heroAsset != null)
            {
                heroBannerUrl = _urlService.GetUrl(heroAsset.ObjectKey);
                heroBannerAlt = heroAsset.AltText;
            }
        }

        var now = DateTime.UtcNow;
        var activeBanners = await _db.Banners
            .AsNoTracking()
            .Where(b => b.IsActive && b.IsPublished &&
                        (!b.StartDateUtc.HasValue || b.StartDateUtc.Value <= now) &&
                        (!b.EndDateUtc.HasValue || b.EndDateUtc.Value >= now) &&
                        b.MediaAssetId.HasValue)
            .OrderBy(b => b.DisplayOrder)
            .Take(12)
            .ToListAsync(cancellationToken);

        var heroSlides = new List<HomeHeroSlideData>();
        if (activeBanners.Count > 0)
        {
            var bannerMediaIds = activeBanners.Select(b => b.MediaAssetId!.Value).Distinct().ToList();
            var bannerMedia = await _db.MediaAssets
                .AsNoTracking()
                .Where(m => bannerMediaIds.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => _urlService.GetUrl(m.ObjectKey), cancellationToken);

            foreach (var b in activeBanners)
            {
                if (heroSlides.Count >= 12) break;
                if (bannerMedia.TryGetValue(b.MediaAssetId!.Value, out var url))
                {
                    heroSlides.Add(new HomeHeroSlideData
                    {
                        ImageUrl = url,
                        Title = b.Title,
                        Subtitle = b.Subtitle,
                        CtaText = b.CtaText,
                        CtaUrl = b.CtaUrl,
                        AltText = b.Title
                    });
                }
            }
        }

        if (!string.IsNullOrEmpty(heroBannerUrl) && !heroSlides.Any(s => s.ImageUrl == heroBannerUrl))
        {
            heroSlides.Insert(0, new HomeHeroSlideData
            {
                ImageUrl = heroBannerUrl,
                Title = heroSection?.Title ?? "Your Journey. Our Kit.",
                Subtitle = heroSection?.Subtitle ?? "Everything you need for your study abroad and travel journey",
                CtaText = "Find My Kit",
                CtaUrl = heroBannerLink,
                AltText = heroBannerAlt ?? "Dreamflykit Hero"
            });
            if (heroSlides.Count > 12)
            {
                heroSlides = heroSlides.Take(12).ToList();
            }
        }

        if (heroSlides.Count < 2)
        {
            var defaultSlides = new List<HomeHeroSlideData>
            {
                new()
                {
                    ImageUrl = "/images/hero/hero.webp",
                    Title = "Your Journey. Our Kit.",
                    Subtitle = "Everything you need for your study abroad and travel journey",
                    CtaText = "Find My Kit",
                    CtaUrl = "/Kits/FindMyKit",
                    AltText = "Dreamflykit - Your Journey. Our Kit."
                },
                new()
                {
                    ImageUrl = "/images/hero/hero-electronics.webp",
                    Title = "International Tech & Power Adapters",
                    Subtitle = "Universal travel adapters, global 5G SIM kits, and heavy-duty power banks",
                    CtaText = "Explore Electronics",
                    CtaUrl = "/category/electronics",
                    AltText = "Dreamflykit Electronics & Power Adapters"
                },
                new()
                {
                    ImageUrl = "/images/hero/hero-travel-gear.webp",
                    Title = "Curated Study Abroad Luggage & Kits",
                    Subtitle = "Durable luggage, packing cubes, and university stationery ready for flight",
                    CtaText = "Shop Travel Gear",
                    CtaUrl = "/category/travel-gear",
                    AltText = "Dreamflykit Study Abroad Travel Gear"
                }
            };

            foreach (var def in defaultSlides)
            {
                if (!heroSlides.Any(s => s.ImageUrl == def.ImageUrl))
                {
                    heroSlides.Add(def);
                }
            }
        }

        var activeCategories = await _db.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .Take(15)
            .ToListAsync(cancellationToken);

        var catMediaIds = activeCategories
            .Where(c => c.ImageMediaAssetId.HasValue)
            .Select(c => c.ImageMediaAssetId!.Value)
            .Distinct()
            .ToList();

        var catMediaMap = catMediaIds.Count > 0
            ? await _db.MediaAssets
                .AsNoTracking()
                .Where(m => catMediaIds.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => _urlService.GetThumbnailUrl(m.ObjectKey), cancellationToken)
            : new Dictionary<Guid, string>();

        var categoryDtos = activeCategories.Select(c => new HomeCategoryData
        {
            Id = c.Id,
            Name = c.Name,
            Slug = c.Slug,
            DisplayOrder = c.DisplayOrder,
            ImageUrl = c.ImageMediaAssetId.HasValue && catMediaMap.TryGetValue(c.ImageMediaAssetId.Value, out var url)
                ? url
                : null
        }).ToList();

        var allActiveProducts = await _productRepository.GetActiveProductsAsync(cancellationToken);

        var trendingDeals = allActiveProducts
            .OrderByDescending(p => p.DiscountPercentage)
            .ThenByDescending(p => p.MRP)
            .Take(10)
            .ToList();

        var featuredProducts = allActiveProducts
            .Where(p => p.IsFeatured)
            .Take(10)
            .ToList();

        if (featuredProducts.Count < 6)
        {
            var fallbackPool = allActiveProducts
                .Where(p => !featuredProducts.Any(fp => fp.ProductId == p.ProductId))
                .Take(10 - featuredProducts.Count);
            featuredProducts.AddRange(fallbackPool);
        }

        var trendingSec = await _db.HomepageSections
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SectionKey == HomepageSectionKey.TrendingDeals, cancellationToken);

        var featuredSec = await _db.HomepageSections
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SectionKey == HomepageSectionKey.FeaturedProducts, cancellationToken);

        var sliderSettings = await _sliderSettingsService.GetSettingsAsync(cancellationToken);

        return new HomeContentDto
        {
            HeroBannerUrl = heroBannerUrl,
            HeroBannerAlt = heroBannerAlt,
            HeroBannerLink = heroBannerLink,
            HeroSlides = heroSlides,
            Categories = categoryDtos,
            TrendingDeals = trendingDeals,
            FeaturedProducts = featuredProducts,
            TrendingDealsTitle = trendingSec?.Title ?? "Top Deals of the Day",
            TrendingDealsSubtitle = trendingSec?.Subtitle ?? "Exclusive student abroad discounts & special offers",
            FeaturedProductsTitle = featuredSec?.Title ?? "Best of Study & Travel Essentials",
            FeaturedProductsSubtitle = featuredSec?.Subtitle ?? "Student-curated essentials trusted worldwide",
            SlideDurationSeconds = sliderSettings.SlideDurationSeconds,
            AutoPlay = sliderSettings.AutoPlay
        };
    }
}
