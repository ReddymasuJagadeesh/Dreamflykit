using Dreamflykit.Application.Content.Models;

namespace Dreamflykit.Application.Content.Interfaces;

public interface IHeroSliderSettingsService
{
    Task<HeroSliderSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task SaveSettingsAsync(int slideDurationSeconds, bool autoPlay, CancellationToken cancellationToken = default);
}

public interface IHomeContentService
{
    Task<HomeContentDto> GetHomeContentAsync(CancellationToken cancellationToken = default);
}

public interface IBannerAdminService
{
    Task<(IReadOnlyList<BannerAdminDto> Banners, int ActiveLiveCount, HeroSliderSettingsDto SliderSettings)> GetAllAsync(CancellationToken cancellationToken = default);
    Task<int> GetNextDisplayOrderAsync(CancellationToken cancellationToken = default);
    Task<BannerAdminDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task CreateAsync(SaveBannerCommand command, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(SaveBannerCommand command, CancellationToken cancellationToken = default);
    Task<(bool Found, string? Title, bool IsActive)> ToggleActiveAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IHomepageSectionAdminService
{
    Task<IReadOnlyList<HomepageSectionAdminDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<HomepageSectionAdminDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(SaveHomepageSectionCommand command, CancellationToken cancellationToken = default);
}

public interface IHeaderAdAdminService
{
    Task<HeaderAdAdminDto> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(SaveHeaderAdCommand command, CancellationToken cancellationToken = default);
}

public interface ILandingPageService
{
    Task<Dreamflykit.Contracts.Pages.LandingPageDto?> GetPublishedBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LandingPageAdminDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LandingPageAdminDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task CreateAsync(SaveLandingPageCommand command, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(SaveLandingPageCommand command, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
