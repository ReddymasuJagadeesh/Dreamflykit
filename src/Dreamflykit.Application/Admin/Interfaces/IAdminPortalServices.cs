using Dreamflykit.Application.Admin.Models;
using Dreamflykit.Domain.Catalog;
using Dreamflykit.Domain.Orders;

namespace Dreamflykit.Application.Admin.Interfaces;

public interface IAdminDashboardService
{
    Task<AdminDashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}

public interface IAdminOrderService
{
    Task<(IReadOnlyList<AdminOrderSummaryDto> Orders, int TotalCount)> GetOrdersAsync(
        OrderStatus? status,
        string? search,
        CancellationToken cancellationToken = default);

    Task<AdminOrderDetailsDto?> GetOrderDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<AdminOrderUpdateResult> UpdateOrderStatusAsync(
        Guid orderId,
        OrderStatus newStatus,
        string? cancellationReason,
        CancellationToken cancellationToken = default);
}

public interface IAdminCategoryService
{
    Task<IReadOnlyList<AdminCategorySummaryDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<List<Category>> GetAllCategoryEntitiesAsync(CancellationToken cancellationToken = default);
    Task<bool> CategorySlugExistsAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task<Guid> CreateCategoryAsync(SaveCategoryCommand command, CancellationToken cancellationToken = default);
    Task<AdminCategoryDetailsDto?> GetCategoryForEditAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> UpdateCategoryAsync(SaveCategoryCommand command, CancellationToken cancellationToken = default);
    Task<(bool Found, string? Name, bool IsActive)> ToggleCategoryAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(bool Found, bool Deleted, string? Message)> DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(bool Found, string? Name)> UpdateDisplayOrderAsync(Guid id, int displayOrder, CancellationToken cancellationToken = default);

    Task<bool> SubcategorySlugExistsAsync(Guid categoryId, string slug, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task<string> CreateSubcategoryAsync(SaveSubcategoryCommand command, CancellationToken cancellationToken = default);
    Task<AdminSubcategoryDetailsDto?> GetSubcategoryForEditAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(bool Found, string? Name)> UpdateSubcategoryAsync(SaveSubcategoryCommand command, CancellationToken cancellationToken = default);
    Task<(bool Found, string? Name, bool IsActive)> ToggleSubcategoryAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(bool Found, bool Deleted, string? Message)> DeleteSubcategoryAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<(Guid Id, string Name)>> GetActiveSubcategoryOptionsAsync(Guid categoryId, CancellationToken cancellationToken = default);
}

public interface IAdminProductService
{
    Task<AdminProductListResult> GetProductsAsync(
        string? search,
        Guid? categoryId,
        string? status,
        Guid? sellerId,
        CancellationToken cancellationToken = default);

    Task<List<Category>> GetCategoriesAsync(bool activeOnly, CancellationToken cancellationToken = default);
    Task<List<Subcategory>> GetSubcategoriesAsync(Guid categoryId, bool activeOnly, CancellationToken cancellationToken = default);

    Task<bool> ProductSlugExistsAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> VariantSkuExistsAsync(string sku, Guid? excludeProductId = null, CancellationToken cancellationToken = default);
    Task<Guid> CreateProductAsync(SaveAdminProductCommand command, CancellationToken cancellationToken = default);
    Task<AdminProductEditDto?> GetProductForEditAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> UpdateProductAsync(SaveAdminProductCommand command, CancellationToken cancellationToken = default);

    Task<AdminProductMediaGalleryDto?> GetProductMediaAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(bool Found, string? ProductName, int NextDisplayOrder)> GetProductMediaUploadTargetAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<(bool Found, string? Name, bool IsActive)> ToggleStatusAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(bool Found, string? Name, bool IsFeatured)> ToggleFeaturedAsync(Guid id, CancellationToken cancellationToken = default);

    Task<AdminReviewProductDto?> GetProductForReviewAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(bool Found, string? Name)> ApprovePriceAsync(
        Guid productId,
        decimal mrp,
        decimal sellingPrice,
        string? sku,
        bool isFeatured,
        Guid reviewerUserId,
        CancellationToken cancellationToken = default);
    Task<(bool Found, string? Name)> RejectProductAsync(Guid productId, string reason, CancellationToken cancellationToken = default);
}
