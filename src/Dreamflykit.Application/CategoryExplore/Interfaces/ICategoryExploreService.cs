using Dreamflykit.Application.CategoryExplore.Models;

namespace Dreamflykit.Application.CategoryExplore.Interfaces;

public interface ICategoryExploreService
{
    Task<CategoryExploreRegistryDto> GetAllHubsAsync(CancellationToken ct = default);
    Task<CategoryExploreHubDto?> GetHubAsync(string hubSlug, CancellationToken ct = default);
    Task<bool> SaveHubAsync(CategoryExploreHubDto hub, CancellationToken ct = default);
    Task<bool> ResetHubDefaultsAsync(string? hubSlug = null, CancellationToken ct = default);
}
