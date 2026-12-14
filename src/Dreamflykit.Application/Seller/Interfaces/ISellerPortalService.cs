using Dreamflykit.Application.Seller.Models;
using Dreamflykit.Domain.Catalog;

namespace Dreamflykit.Application.Seller.Interfaces;

public interface ISellerPortalService
{
    Task<SellerDashboardDto> GetDashboardAsync(Guid sellerId, CancellationToken cancellationToken = default);
    Task<SellerProductListResult> GetProductsAsync(Guid sellerId, string? search, string? status, CancellationToken cancellationToken = default);
    Task<List<Category>> GetAllowedCategoriesAsync(Guid sellerId, CancellationToken cancellationToken = default);
    Task<List<Subcategory>> GetActiveSubcategoriesAsync(Guid categoryId, CancellationToken cancellationToken = default);
    Task<bool> ProductSlugExistsAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task<(Guid ProductId, string ProductName)> CreateProductAsync(SaveSellerProductCommand command, CancellationToken cancellationToken = default);
    Task<SellerProductEditDto?> GetProductForEditAsync(Guid id, Guid sellerId, CancellationToken cancellationToken = default);
    Task<(bool Found, string? ProductName)> UpdateProductAsync(SaveSellerProductCommand command, CancellationToken cancellationToken = default);
    Task<int> PromoteAllAsync(Guid sellerId, CancellationToken cancellationToken = default);
    Task<(bool Found, string? ProductName, bool IsPromoted)> TogglePromoteAsync(Guid id, Guid sellerId, CancellationToken cancellationToken = default);
    Task<(bool Found, bool Deleted, string? Message)> DeleteProductAsync(Guid id, Guid sellerId, CancellationToken cancellationToken = default);
    Task<SellerProductMediaGalleryDto?> GetProductMediaAsync(Guid id, Guid sellerId, CancellationToken cancellationToken = default);
    Task<(bool Found, string? ProductName)> GetProductBasicInfoAsync(Guid id, Guid sellerId, CancellationToken cancellationToken = default);
    Task AddMediaToProductAsync(Guid productId, Guid mediaAssetId, string altText, CancellationToken cancellationToken = default);
}
