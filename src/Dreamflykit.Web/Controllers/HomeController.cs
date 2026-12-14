using Dreamflykit.Application.Content.Interfaces;
using Dreamflykit.Application.Geography;
using Dreamflykit.Web.Models.Home;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly ICountryService _countryService;
    private readonly IHomeContentService _homeContentService;

    public HomeController(
        ICountryService countryService,
        IHomeContentService homeContentService)
    {
        _countryService = countryService;
        _homeContentService = homeContentService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var countries = await _countryService.GetActiveCountriesWithKitsAsync(cancellationToken);
        var content = await _homeContentService.GetHomeContentAsync(cancellationToken);

        var model = new HomeViewModel
        {
            CountryKits = countries
                .Select(country => new HomeCountryKitViewModel
                {
                    CountryName = country.CountryName,
                    CountryRouteValue = country.CountryName
                })
                .ToList(),
            HeroBannerUrl = content.HeroBannerUrl,
            HeroBannerAlt = content.HeroBannerAlt,
            HeroBannerLink = content.HeroBannerLink,
            HeroSlides = content.HeroSlides
                .Select(s => new HomeHeroSlideDto
                {
                    ImageUrl = s.ImageUrl,
                    Title = s.Title,
                    Subtitle = s.Subtitle,
                    CtaText = s.CtaText,
                    CtaUrl = s.CtaUrl,
                    AltText = s.AltText
                })
                .ToList(),
            Banners = Array.Empty<HomeBannerDto>(),
            Categories = content.Categories
                .Select(c => new HomeCategoryDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    DisplayOrder = c.DisplayOrder,
                    ImageUrl = c.ImageUrl
                })
                .ToList(),
            TrendingDeals = content.TrendingDeals.ToList(),
            FeaturedProducts = content.FeaturedProducts.ToList(),
            TrendingDealsTitle = content.TrendingDealsTitle,
            TrendingDealsSubtitle = content.TrendingDealsSubtitle,
            FeaturedProductsTitle = content.FeaturedProductsTitle,
            FeaturedProductsSubtitle = content.FeaturedProductsSubtitle,
            SlideDurationSeconds = content.SlideDurationSeconds,
            AutoPlay = content.AutoPlay
        };

        return View(model);
    }
}
