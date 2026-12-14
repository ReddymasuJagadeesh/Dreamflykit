using Dreamflykit.Application.Identity.Models;
using Dreamflykit.Domain.Catalog;

namespace Dreamflykit.Application.Identity.Interfaces;

public interface IAdminSellerService
{
    Task<IReadOnlyList<AdminSellerSummary>> GetSellersAsync(string? search, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Category>> GetActiveCategoriesAsync(CancellationToken cancellationToken = default);
    Task<AdminActionResult> CreateSellerAsync(CreateSellerCommand command, CancellationToken cancellationToken = default);
    Task<AdminSellerDetails?> GetSellerForEditAsync(Guid sellerId, CancellationToken cancellationToken = default);
    Task<AdminActionResult> UpdateSellerAsync(UpdateSellerCommand command, CancellationToken cancellationToken = default);
    Task<AdminActionResult> ToggleSellerLockAsync(Guid sellerId, CancellationToken cancellationToken = default);
}
