using Dreamflykit.Application.Catalog.Models;

namespace Dreamflykit.Application.Content.Models;

public sealed record HeroSliderSettingsDto(int SlideDurationSeconds, bool AutoPlay);

public sealed class HomeContentDto
{
    public string? HeroBannerUrl { get; init; }
    public string? HeroBannerAlt { get; init; }
    public string? HeroBannerLink { get; init; }
    public IReadOnlyList<HomeHeroSlideData> HeroSlides { get; init; } = Array.Empty<HomeHeroSlideData>();
    public IReadOnlyList<HomeCategoryData> Categories { get; init; } = Array.Empty<HomeCategoryData>();
    public IReadOnlyList<ProductListItem> TrendingDeals { get; init; } = Array.Empty<ProductListItem>();
    public IReadOnlyList<ProductListItem> FeaturedProducts { get; init; } = Array.Empty<ProductListItem>();
    public string TrendingDealsTitle { get; init; } = "Top Deals of the Day";
    public string TrendingDealsSubtitle { get; init; } = "Exclusive student abroad discounts & special offers";
    public string FeaturedProductsTitle { get; init; } = "Best of Study & Travel Essentials";
    public string FeaturedProductsSubtitle { get; init; } = "Student-curated essentials trusted worldwide";
    public int SlideDurationSeconds { get; init; } = 5;
    public bool AutoPlay { get; init; } = true;
}

public sealed class HomeHeroSlideData
{
    public string ImageUrl { get; init; } = string.Empty;
    public string? Title { get; init; }
    public string? Subtitle { get; init; }
    public string? CtaText { get; init; }
    public string? CtaUrl { get; init; }
    public string? AltText { get; init; }
}

public sealed class HomeCategoryData
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public int DisplayOrder { get; init; }
    public string? ImageUrl { get; init; }
}

public sealed class BannerAdminDto
{
    public Guid Id { get; init; }
    public Guid? MediaAssetId { get; init; }
    public string? ImageUrl { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Subtitle { get; init; }
    public string? CtaText { get; init; }
    public string? CtaUrl { get; init; }
    public int DisplayOrder { get; init; }
    public bool IsActive { get; init; }
    public bool IsPublished { get; init; }
    public DateTime? StartDateUtc { get; init; }
    public DateTime? EndDateUtc { get; init; }
    public bool IsLiveInHero { get; init; }
}

public sealed class SaveBannerCommand
{
    public Guid? Id { get; init; }
    public Guid? MediaAssetId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Subtitle { get; init; }
    public string? CtaText { get; init; }
    public string? CtaUrl { get; init; }
    public int DisplayOrder { get; init; }
    public bool IsActive { get; init; }
    public bool IsPublished { get; init; }
    public DateTime? StartDateUtc { get; init; }
    public DateTime? EndDateUtc { get; init; }
    public Guid ActorUserId { get; init; }
}

public sealed class HomepageSectionAdminDto
{
    public Guid Id { get; init; }
    public string SectionKey { get; init; } = string.Empty;
    public Guid? MediaAssetId { get; init; }
    public string? ImageUrl { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Subtitle { get; init; }
    public int DisplayOrder { get; init; }
    public bool IsActive { get; init; }
    public bool IsPublished { get; init; }
}

public sealed class SaveHomepageSectionCommand
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Subtitle { get; init; }
    public int DisplayOrder { get; init; }
    public Guid? MediaAssetId { get; init; }
    public bool IsActive { get; init; }
    public bool IsPublished { get; init; }
    public Guid ActorUserId { get; init; }
}

public sealed class HeaderAdAdminDto
{
    public Guid? Id { get; init; }
    public Guid? MediaAssetId { get; init; }
    public string? CurrentImageUrl { get; init; }
    public string Title { get; init; } = "Dreamflykit Special Offers";
    public string Subtitle { get; init; } = "Exclusive student travel deals & partner perks";
    public string BadgeText { get; init; } = "SPECIAL OFFER";
    public string RedirectUrl { get; init; } = "/study-abroad-hub";
    public string DisplayMode { get; init; } = "Hybrid";
    public bool OpenInNewTab { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed class SaveHeaderAdCommand
{
    public Guid? MediaAssetId { get; init; }
    public bool RemoveExistingImage { get; init; }
    public string? LocalSavedImagePath { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Subtitle { get; init; }
    public string? BadgeText { get; init; }
    public string RedirectUrl { get; init; } = "/study-abroad-hub";
    public string? DisplayMode { get; init; }
    public bool OpenInNewTab { get; init; }
    public bool IsActive { get; init; }
    public Guid ActorUserId { get; init; }
}

public sealed class LandingPageAdminDto
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public Guid? HeroMediaAssetId { get; init; }
    public string? HeroImageUrl { get; init; }
    public string Status { get; init; } = "Draft";
    public DateTime? StartDateUtc { get; init; }
    public DateTime? EndDateUtc { get; init; }
}

public sealed class SaveLandingPageCommand
{
    public Guid? Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public Guid? HeroMediaAssetId { get; init; }
    public string Status { get; init; } = "Draft";
    public DateTime? StartDateUtc { get; init; }
    public DateTime? EndDateUtc { get; init; }
    public Guid ActorUserId { get; init; }
}
