using Dreamflykit.Domain.Catalog;
using Dreamflykit.Domain.Orders;

namespace Dreamflykit.Application.Admin.Models;

public sealed class AdminDashboardSummaryDto
{
    public int TotalOrders { get; init; }
    public decimal TotalRevenue { get; init; }
    public int TotalProducts { get; init; }
    public int TotalCustomers { get; init; }
    public int PendingOrders { get; init; }
    public int DeliveredOrders { get; init; }
    public int PendingSellerApprovals { get; init; }
    public int TotalSellers { get; init; }
    public IReadOnlyList<AdminOrderSummaryDto> RecentOrders { get; init; } = Array.Empty<AdminOrderSummaryDto>();
}

public sealed class AdminOrderSummaryDto
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public string CustomerName { get; init; } = "Customer";
    public string CustomerEmail { get; init; } = "N/A";
    public int ItemCount { get; init; }
    public decimal TotalAmount { get; init; }
    public OrderStatus Status { get; init; }
    public DateTime CreatedAtUtc { get; init; }
}

public sealed class AdminOrderDetailsDto
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public string CustomerName { get; init; } = "Customer";
    public string CustomerEmail { get; init; } = "N/A";
    public string CustomerPhone { get; init; } = string.Empty;
    public OrderStatus Status { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal Subtotal { get; init; }
    public decimal ShippingFee { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? ShippedAtUtc { get; init; }
    public DateTime? DeliveredAtUtc { get; init; }
    public string ShippingFullName { get; init; } = string.Empty;
    public string ShippingPhone { get; init; } = string.Empty;
    public string ShippingAddressLine { get; init; } = string.Empty;
    public string ShippingCity { get; init; } = string.Empty;
    public string ShippingState { get; init; } = string.Empty;
    public string ShippingPostalCode { get; init; } = string.Empty;
    public string ShippingCountry { get; init; } = string.Empty;
    public string? CancellationReason { get; init; }
    public string? PaymentOrderId { get; init; }
    public IReadOnlyList<AdminOrderLineDto> Items { get; init; } = Array.Empty<AdminOrderLineDto>();
}

public sealed class AdminOrderLineDto
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string VariantName { get; init; } = string.Empty;
    public string Sku { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
    public string? ImageUrl { get; init; }
}

public sealed class AdminOrderUpdateResult
{
    public bool Found { get; init; } = true;
    public bool Succeeded { get; init; }
    public string Message { get; init; } = string.Empty;
}

public sealed class AdminCategorySummaryDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public int DisplayOrder { get; init; }
    public bool IsActive { get; init; }
    public Guid? ImageMediaAssetId { get; init; }
    public string? ImageUrl { get; init; }
    public int ProductCount { get; init; }
    public IReadOnlyList<AdminSubcategorySummaryDto> Subcategories { get; init; } = Array.Empty<AdminSubcategorySummaryDto>();
}

public sealed class AdminSubcategorySummaryDto
{
    public Guid Id { get; init; }
    public Guid CategoryId { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public int DisplayOrder { get; init; }
    public bool IsActive { get; init; }
    public Guid? ImageMediaAssetId { get; init; }
    public string? ImageUrl { get; init; }
    public int ProductCount { get; init; }
}

public sealed class AdminCategoryDetailsDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public int DisplayOrder { get; init; }
    public bool IsActive { get; init; }
    public Guid? ImageMediaAssetId { get; init; }
    public string? ImagePreviewUrl { get; init; }
}

public sealed class AdminSubcategoryDetailsDto
{
    public Guid Id { get; init; }
    public Guid CategoryId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public int DisplayOrder { get; init; }
    public bool IsActive { get; init; }
    public Guid? ImageMediaAssetId { get; init; }
    public string? ImagePreviewUrl { get; init; }
}

public sealed class SaveCategoryCommand
{
    public Guid? Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public int DisplayOrder { get; init; }
    public bool IsActive { get; init; }
    public Guid? ImageMediaAssetId { get; init; }
    public bool ClearImageWhenEmpty { get; init; }
}

public sealed class SaveSubcategoryCommand
{
    public Guid? Id { get; init; }
    public Guid CategoryId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public int DisplayOrder { get; init; }
    public bool IsActive { get; init; }
    public Guid? ImageMediaAssetId { get; init; }
    public bool ClearImageWhenEmpty { get; init; }
}

public sealed class AdminProductListResult
{
    public IReadOnlyList<AdminProductSummaryDto> Products { get; init; } = Array.Empty<AdminProductSummaryDto>();
    public int TotalCount { get; init; }
    public int PendingApprovalCount { get; init; }
}

public sealed class AdminProductSummaryDto
{
    public Guid ProductId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string CategoryName { get; init; } = string.Empty;
    public decimal SellingPrice { get; init; }
    public decimal Mrp { get; init; }
    public string? ImageUrl { get; init; }
    public bool IsActive { get; init; }
    public bool IsFeatured { get; init; }
    public bool IsPromoted { get; init; }
    public ProductApprovalStatus ApprovalStatus { get; init; }
    public Guid? SellerId { get; init; }
    public string? SellerName { get; init; }
    public string? RejectionReason { get; init; }
}

public sealed class AdminProductEditDto
{
    public Guid Id { get; init; }
    public Guid CategoryId { get; init; }
    public Guid? SubcategoryId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string ShortDescription { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int DisplayOrder { get; init; }
    public bool IsFeatured { get; init; }
    public bool IsActive { get; init; }
    public Guid VariantId { get; init; }
    public string Sku { get; init; } = string.Empty;
    public decimal Mrp { get; init; }
    public decimal SellingPrice { get; init; }
    public Guid? PrimaryMediaAssetId { get; init; }
    public string? PrimaryImagePreviewUrl { get; init; }
}

public sealed class SaveAdminProductCommand
{
    public Guid? Id { get; init; }
    public Guid CategoryId { get; init; }
    public Guid? SubcategoryId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string ShortDescription { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int DisplayOrder { get; init; }
    public bool IsFeatured { get; init; }
    public bool IsActive { get; init; }
    public string Sku { get; init; } = string.Empty;
    public decimal Mrp { get; init; }
    public decimal SellingPrice { get; init; }
    public Guid? PrimaryMediaAssetId { get; init; }
}

public sealed class AdminProductMediaGalleryDto
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string ProductSlug { get; init; } = string.Empty;
    public IReadOnlyList<AdminProductMediaItemDto> MediaItems { get; init; } = Array.Empty<AdminProductMediaItemDto>();
}

public sealed class AdminProductMediaItemDto
{
    public Guid ProductMediaId { get; init; }
    public Guid? MediaAssetId { get; init; }
    public string? Url { get; init; }
    public string? AltText { get; init; }
    public int DisplayOrder { get; init; }
    public bool IsPrimary { get; init; }
}

public sealed class AdminReviewProductDto
{
    public Guid ProductId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string CategoryName { get; init; } = string.Empty;
    public string? SubcategoryName { get; init; }
    public string ShortDescription { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public Guid? SellerId { get; init; }
    public string? SellerName { get; init; }
    public string? SellerEmail { get; init; }
    public string? SellerPhone { get; init; }
    public ProductApprovalStatus ApprovalStatus { get; init; }
    public string? RejectionReason { get; init; }
    public string? ImageUrl { get; init; }
    public List<string> AdditionalImages { get; init; } = new();
    public DateTime CreatedAtUtc { get; init; }
    public decimal Mrp { get; init; }
    public decimal SellingPrice { get; init; }
    public string Sku { get; init; } = string.Empty;
    public bool IsFeatured { get; init; }
}
