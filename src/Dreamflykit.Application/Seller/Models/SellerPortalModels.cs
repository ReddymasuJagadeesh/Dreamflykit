using Dreamflykit.Domain.Catalog;

namespace Dreamflykit.Application.Seller.Models;

public sealed class SellerDashboardDto
{
    public string SellerName { get; init; } = "Seller Partner";
    public string SellerEmail { get; init; } = string.Empty;
    public int TotalProducts { get; init; }
    public int PendingCount { get; init; }
    public int ApprovedCount { get; init; }
    public int RejectedCount { get; init; }
    public int PromotedCount { get; init; }
    public IReadOnlyList<SellerProductSummaryDto> RecentProducts { get; init; } = Array.Empty<SellerProductSummaryDto>();
}

public sealed class SellerProductListResult
{
    public IReadOnlyList<SellerProductSummaryDto> Products { get; init; } = Array.Empty<SellerProductSummaryDto>();
    public int TotalCount { get; init; }
    public int PendingCount { get; init; }
    public int ApprovedCount { get; init; }
    public int RejectedCount { get; init; }
    public int PromotedCount { get; init; }
}

public sealed class SellerProductSummaryDto
{
    public Guid ProductId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string CategoryName { get; init; } = "Uncategorized";
    public string? SubcategoryName { get; init; }
    public decimal SellingPrice { get; init; }
    public decimal Mrp { get; init; }
    public string? ImageUrl { get; init; }
    public bool IsActive { get; init; }
    public bool IsPromoted { get; init; }
    public ProductApprovalStatus ApprovalStatus { get; init; }
    public string? RejectionReason { get; init; }
    public DateTime CreatedAtUtc { get; init; }
}

public sealed class SellerProductEditDto
{
    public Guid ProductId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public Guid CategoryId { get; init; }
    public Guid? SubcategoryId { get; init; }
    public string ShortDescription { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string? ExistingImageUrl { get; init; }
    public ProductApprovalStatus ApprovalStatus { get; init; }
    public string? RejectionReason { get; init; }
    public decimal CurrentSellingPrice { get; init; }
    public decimal CurrentMrp { get; init; }
}

public sealed class SaveSellerProductCommand
{
    public Guid SellerId { get; init; }
    public Guid? ProductId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public Guid CategoryId { get; init; }
    public Guid? SubcategoryId { get; init; }
    public string ShortDescription { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public Guid? UploadedMediaAssetId { get; init; }
    public string? AltText { get; init; }
}

public sealed class SellerProductMediaGalleryDto
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public IReadOnlyList<SellerProductMediaItemDto> MediaItems { get; init; } = Array.Empty<SellerProductMediaItemDto>();
}

public sealed class SellerProductMediaItemDto
{
    public Guid MediaId { get; init; }
    public string Url { get; init; } = string.Empty;
    public string? AltText { get; init; }
    public bool IsPrimary { get; init; }
}
