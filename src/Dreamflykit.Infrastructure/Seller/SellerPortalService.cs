using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Application.Seller.Interfaces;
using Dreamflykit.Application.Seller.Models;
using Dreamflykit.Domain.Catalog;
using Dreamflykit.Infrastructure.Identity;
using Dreamflykit.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dreamflykit.Infrastructure.Seller;

public sealed class SellerPortalService : ISellerPortalService
{
    private readonly DreamflykitDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMediaUrlService _urlService;

    public SellerPortalService(
        DreamflykitDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IMediaUrlService urlService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _urlService = urlService;
    }

    public async Task<SellerDashboardDto> GetDashboardAsync(Guid sellerId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(sellerId.ToString());

        var productsQuery = _dbContext.Products
            .AsNoTracking()
            .Where(p => p.SellerId == sellerId);

        var total = await productsQuery.CountAsync(cancellationToken);
        var pending = await productsQuery.CountAsync(p => p.ApprovalStatus == ProductApprovalStatus.PendingApproval, cancellationToken);
        var approved = await productsQuery.CountAsync(p => p.ApprovalStatus == ProductApprovalStatus.Approved, cancellationToken);
        var rejected = await productsQuery.CountAsync(p => p.ApprovalStatus == ProductApprovalStatus.Rejected, cancellationToken);
        var promoted = await productsQuery.CountAsync(p => p.IsPromoted, cancellationToken);

        var recentRaw = await productsQuery
            .OrderByDescending(p => p.CreatedAtUtc)
            .Take(8)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Slug,
                CategoryName = _dbContext.Categories.Where(c => c.Id == p.CategoryId).Select(c => c.Name).FirstOrDefault() ?? "Uncategorized",
                SellingPrice = _dbContext.ProductVariants.Where(v => v.ProductId == p.Id && v.IsActive).OrderBy(v => v.SellingPrice).Select(v => v.SellingPrice).FirstOrDefault(),
                Mrp = _dbContext.ProductVariants.Where(v => v.ProductId == p.Id && v.IsActive).OrderBy(v => v.SellingPrice).Select(v => v.Mrp).FirstOrDefault(),
                MediaInfo = _dbContext.ProductMedia.Where(m => m.ProductId == p.Id && m.IsActive).OrderBy(m => m.DisplayOrder).Select(m => new { m.MediaUrl, m.MediaAssetId }).FirstOrDefault(),
                p.IsActive,
                p.IsPromoted,
                p.ApprovalStatus,
                p.RejectionReason,
                CreatedAtUtc = p.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        var recentList = recentRaw.Select(p => new SellerProductSummaryDto
        {
            ProductId = p.Id,
            Name = p.Name,
            Slug = p.Slug,
            CategoryName = p.CategoryName,
            SellingPrice = p.SellingPrice,
            Mrp = p.Mrp,
            ImageUrl = p.MediaInfo?.MediaUrl ?? "/images/products/product-placeholder.webp",
            IsActive = p.IsActive,
            IsPromoted = p.IsPromoted,
            ApprovalStatus = p.ApprovalStatus,
            RejectionReason = p.RejectionReason,
            CreatedAtUtc = p.CreatedAtUtc
        }).ToList();

        return new SellerDashboardDto
        {
            SellerName = user != null ? $"{user.FirstName} {user.LastName}".Trim() : "Seller Partner",
            SellerEmail = user?.Email ?? "",
            TotalProducts = total,
            PendingCount = pending,
            ApprovedCount = approved,
            RejectedCount = rejected,
            PromotedCount = promoted,
            RecentProducts = recentList
        };
    }

    public async Task<SellerProductListResult> GetProductsAsync(
        Guid sellerId,
        string? search,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Products.AsNoTracking().Where(p => p.SellerId == sellerId);

        var totalCount = await query.CountAsync(cancellationToken);
        var pendingCount = await query.CountAsync(p => p.ApprovalStatus == ProductApprovalStatus.PendingApproval, cancellationToken);
        var approvedCount = await query.CountAsync(p => p.ApprovalStatus == ProductApprovalStatus.Approved, cancellationToken);
        var rejectedCount = await query.CountAsync(p => p.ApprovalStatus == ProductApprovalStatus.Rejected, cancellationToken);
        var promotedCount = await query.CountAsync(p => p.IsPromoted, cancellationToken);

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status.Equals("PendingApproval", StringComparison.OrdinalIgnoreCase))
                query = query.Where(p => p.ApprovalStatus == ProductApprovalStatus.PendingApproval);
            else if (status.Equals("Approved", StringComparison.OrdinalIgnoreCase))
                query = query.Where(p => p.ApprovalStatus == ProductApprovalStatus.Approved);
            else if (status.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
                query = query.Where(p => p.ApprovalStatus == ProductApprovalStatus.Rejected);
            else if (status.Equals("Promoted", StringComparison.OrdinalIgnoreCase))
                query = query.Where(p => p.IsPromoted);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(p => p.Name.ToLower().Contains(term) || p.Slug.Contains(term));
        }

        var rawItems = await query
            .OrderByDescending(p => p.CreatedAtUtc)
            .Take(100)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Slug,
                CategoryName = _dbContext.Categories.Where(c => c.Id == p.CategoryId).Select(c => c.Name).FirstOrDefault() ?? "Uncategorized",
                SubcategoryName = p.SubcategoryId.HasValue ? _dbContext.Subcategories.Where(s => s.Id == p.SubcategoryId.Value).Select(s => s.Name).FirstOrDefault() : null,
                SellingPrice = _dbContext.ProductVariants.Where(v => v.ProductId == p.Id && v.IsActive).OrderBy(v => v.SellingPrice).Select(v => v.SellingPrice).FirstOrDefault(),
                Mrp = _dbContext.ProductVariants.Where(v => v.ProductId == p.Id && v.IsActive).OrderBy(v => v.SellingPrice).Select(v => v.Mrp).FirstOrDefault(),
                MediaInfo = _dbContext.ProductMedia.Where(m => m.ProductId == p.Id && m.IsActive).OrderBy(m => m.DisplayOrder).Select(m => new { m.MediaUrl, m.MediaAssetId }).FirstOrDefault(),
                p.IsActive,
                p.IsPromoted,
                p.ApprovalStatus,
                p.RejectionReason,
                CreatedAtUtc = p.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        var assetIds = rawItems.Where(p => p.MediaInfo?.MediaAssetId != null).Select(p => p.MediaInfo!.MediaAssetId!.Value).Distinct().ToList();
        var assetMap = await _dbContext.MediaAssets
            .AsNoTracking()
            .Where(a => assetIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => _urlService.GetThumbnailUrl(a.ObjectKey), cancellationToken);

        var items = rawItems.Select(p =>
        {
            string? imageUrl = null;
            if (p.MediaInfo != null)
            {
                if (p.MediaInfo.MediaAssetId.HasValue && assetMap.TryGetValue(p.MediaInfo.MediaAssetId.Value, out var cdnUrl))
                    imageUrl = cdnUrl;
                else if (!string.IsNullOrWhiteSpace(p.MediaInfo.MediaUrl))
                    imageUrl = p.MediaInfo.MediaUrl;
            }

            return new SellerProductSummaryDto
            {
                ProductId = p.Id,
                Name = p.Name,
                Slug = p.Slug,
                CategoryName = p.CategoryName,
                SubcategoryName = p.SubcategoryName,
                SellingPrice = p.SellingPrice,
                Mrp = p.Mrp,
                ImageUrl = imageUrl,
                IsActive = p.IsActive,
                IsPromoted = p.IsPromoted,
                ApprovalStatus = p.ApprovalStatus,
                RejectionReason = p.RejectionReason,
                CreatedAtUtc = p.CreatedAtUtc
            };
        }).ToList();

        return new SellerProductListResult
        {
            Products = items,
            TotalCount = totalCount,
            PendingCount = pendingCount,
            ApprovedCount = approvedCount,
            RejectedCount = rejectedCount,
            PromotedCount = promotedCount
        };
    }

    public async Task<List<Category>> GetAllowedCategoriesAsync(Guid sellerId, CancellationToken cancellationToken = default)
    {
        var assignedCategoryIds = await _dbContext.SellerCategoryAssignments
            .AsNoTracking()
            .Where(a => a.SellerId == sellerId)
            .Select(a => a.CategoryId)
            .ToListAsync(cancellationToken);

        var query = _dbContext.Categories
            .AsNoTracking()
            .Where(c => c.IsActive);

        if (assignedCategoryIds.Count > 0)
        {
            query = query.Where(c => assignedCategoryIds.Contains(c.Id));
        }

        return await query
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Subcategory>> GetActiveSubcategoriesAsync(Guid categoryId, CancellationToken cancellationToken = default)
        => _dbContext.Subcategories
            .AsNoTracking()
            .Where(s => s.CategoryId == categoryId && s.IsActive)
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Name)
            .ToListAsync(cancellationToken);

    public Task<bool> ProductSlugExistsAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var clean = slug.Trim().ToLowerInvariant();
        return excludeId.HasValue
            ? _dbContext.Products.AnyAsync(p => p.Slug == clean && p.Id != excludeId.Value, cancellationToken)
            : _dbContext.Products.AnyAsync(p => p.Slug == clean, cancellationToken);
    }

    public async Task<(Guid ProductId, string ProductName)> CreateProductAsync(SaveSellerProductCommand command, CancellationToken cancellationToken = default)
    {
        var shortDesc = !string.IsNullOrWhiteSpace(command.ShortDescription)
            ? command.ShortDescription.Trim()
            : ((command.Description?.Length ?? 0) > 180 ? command.Description!.Substring(0, 180) + "..." : (command.Description ?? string.Empty)).Trim();

        var product = new Product(
            command.CategoryId,
            command.Name.Trim(),
            command.Slug.Trim().ToLowerInvariant(),
            shortDesc,
            (command.Description ?? string.Empty).Trim(),
            displayOrder: 0);

        if (command.SubcategoryId.HasValue && command.SubcategoryId.Value != Guid.Empty)
        {
            product.SetSubcategory(command.SubcategoryId.Value);
        }

        product.AssignSeller(command.SellerId);
        _dbContext.Products.Add(product);

        if (command.UploadedMediaAssetId.HasValue)
        {
            var media = new ProductMedia(
                product.Id,
                command.UploadedMediaAssetId.Value,
                !string.IsNullOrWhiteSpace(command.AltText) ? command.AltText.Trim() : product.Name,
                displayOrder: 0,
                isPrimary: true);

            var asset = await _dbContext.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == command.UploadedMediaAssetId.Value, cancellationToken);
            if (asset != null)
            {
                media.SetMediaUrl(_urlService.GetCardUrl(asset.ObjectKey));
            }

            _dbContext.ProductMedia.Add(media);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (product.Id, product.Name);
    }

    public async Task<SellerProductEditDto?> GetProductForEditAsync(Guid id, Guid sellerId, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == sellerId, cancellationToken);

        if (product is null) return null;

        var primaryMedia = await _dbContext.ProductMedia
            .AsNoTracking()
            .Where(m => m.ProductId == id && m.IsActive)
            .OrderBy(m => m.IsPrimary ? 0 : 1)
            .FirstOrDefaultAsync(cancellationToken);

        string? imgUrl = null;
        if (primaryMedia != null)
        {
            if (primaryMedia.MediaAssetId.HasValue)
            {
                var asset = await _dbContext.MediaAssets.FirstOrDefaultAsync(a => a.Id == primaryMedia.MediaAssetId.Value, cancellationToken);
                if (asset != null) imgUrl = _urlService.GetCardUrl(asset.ObjectKey);
            }
            if (string.IsNullOrEmpty(imgUrl)) imgUrl = primaryMedia.MediaUrl;
        }

        var variant = await _dbContext.ProductVariants
            .AsNoTracking()
            .Where(v => v.ProductId == id)
            .OrderByDescending(v => v.IsDefault)
            .FirstOrDefaultAsync(cancellationToken);

        return new SellerProductEditDto
        {
            ProductId = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            CategoryId = product.CategoryId,
            SubcategoryId = product.SubcategoryId,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            ExistingImageUrl = imgUrl,
            ApprovalStatus = product.ApprovalStatus,
            RejectionReason = product.RejectionReason,
            CurrentSellingPrice = variant?.SellingPrice ?? 0,
            CurrentMrp = variant?.Mrp ?? 0
        };
    }

    public async Task<(bool Found, string? ProductName)> UpdateProductAsync(SaveSellerProductCommand command, CancellationToken cancellationToken = default)
    {
        if (!command.ProductId.HasValue) return (false, null);

        var product = await _dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == command.ProductId.Value && p.SellerId == command.SellerId, cancellationToken);

        if (product is null) return (false, null);

        var shortDesc = !string.IsNullOrWhiteSpace(command.ShortDescription)
            ? command.ShortDescription.Trim()
            : (command.Description.Length > 180 ? command.Description.Substring(0, 180) + "..." : command.Description).Trim();

        product.Update(
            command.CategoryId,
            command.Name.Trim(),
            command.Slug.Trim().ToLowerInvariant(),
            shortDesc,
            command.Description.Trim(),
            product.DisplayOrder);

        if (command.SubcategoryId.HasValue && command.SubcategoryId.Value != Guid.Empty)
            product.SetSubcategory(command.SubcategoryId.Value);
        else
            product.RemoveSubcategory();

        if (product.ApprovalStatus == ProductApprovalStatus.Rejected)
        {
            product.ResubmitForApproval();
        }

        if (command.UploadedMediaAssetId.HasValue)
        {
            var existingPrimaries = await _dbContext.ProductMedia
                .Where(m => m.ProductId == product.Id && m.IsPrimary)
                .ToListAsync(cancellationToken);
            foreach (var ep in existingPrimaries)
            {
                ep.SetPrimary(false);
            }

            var media = new ProductMedia(
                product.Id,
                command.UploadedMediaAssetId.Value,
                !string.IsNullOrWhiteSpace(command.AltText) ? command.AltText.Trim() : command.Name.Trim(),
                displayOrder: 0,
                isPrimary: true);

            var asset = await _dbContext.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == command.UploadedMediaAssetId.Value, cancellationToken);
            if (asset != null)
            {
                media.SetMediaUrl(_urlService.GetCardUrl(asset.ObjectKey));
            }

            _dbContext.ProductMedia.Add(media);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, product.Name);
    }

    public async Task<int> PromoteAllAsync(Guid sellerId, CancellationToken cancellationToken = default)
    {
        var products = await _dbContext.Products
            .Where(p => p.SellerId == sellerId)
            .ToListAsync(cancellationToken);

        if (products.Count == 0) return 0;

        foreach (var p in products)
        {
            p.SetPromoted(true);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return products.Count;
    }

    public async Task<(bool Found, string? ProductName, bool IsPromoted)> TogglePromoteAsync(Guid id, Guid sellerId, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == sellerId, cancellationToken);

        if (product is null) return (false, null, false);

        product.SetPromoted(!product.IsPromoted);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, product.Name, product.IsPromoted);
    }

    public async Task<(bool Found, bool Deleted, string? Message)> DeleteProductAsync(Guid id, Guid sellerId, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == sellerId, cancellationToken);

        if (product is null) return (false, false, null);

        if (product.ApprovalStatus == ProductApprovalStatus.Approved)
        {
            return (true, false, "Live, approved products cannot be deleted directly. Please contact Super Admin.");
        }

        _dbContext.Products.Remove(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, true, $"Product '{product.Name}' was deleted.");
    }

    public async Task<SellerProductMediaGalleryDto?> GetProductMediaAsync(Guid id, Guid sellerId, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == sellerId, cancellationToken);

        if (product is null) return null;

        var mediaList = await _dbContext.ProductMedia
            .AsNoTracking()
            .Where(m => m.ProductId == id && m.IsActive)
            .OrderBy(m => m.IsPrimary ? 0 : 1)
            .ThenBy(m => m.DisplayOrder)
            .ToListAsync(cancellationToken);

        var assetIds = mediaList.Where(m => m.MediaAssetId.HasValue).Select(m => m.MediaAssetId!.Value).Distinct().ToList();
        var assetMap = await _dbContext.MediaAssets
            .AsNoTracking()
            .Where(a => assetIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => _urlService.GetCardUrl(a.ObjectKey), cancellationToken);

        var items = mediaList.Select(m =>
        {
            var url = "";
            if (m.MediaAssetId.HasValue && assetMap.TryGetValue(m.MediaAssetId.Value, out var cdnUrl))
                url = cdnUrl;
            else if (!string.IsNullOrWhiteSpace(m.MediaUrl))
                url = m.MediaUrl;

            return new SellerProductMediaItemDto
            {
                MediaId = m.Id,
                Url = url,
                AltText = m.AltText,
                IsPrimary = m.IsPrimary
            };
        }).ToList();

        return new SellerProductMediaGalleryDto
        {
            ProductId = product.Id,
            ProductName = product.Name,
            MediaItems = items
        };
    }

    public async Task<(bool Found, string? ProductName)> GetProductBasicInfoAsync(Guid id, Guid sellerId, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == sellerId, cancellationToken);

        return product is null ? (false, null) : (true, product.Name);
    }

    public async Task AddMediaToProductAsync(Guid productId, Guid mediaAssetId, string altText, CancellationToken cancellationToken = default)
    {
        var isFirst = !await _dbContext.ProductMedia.AnyAsync(m => m.ProductId == productId && m.IsActive, cancellationToken);
        var media = new ProductMedia(
            productId,
            mediaAssetId,
            altText.Trim(),
            displayOrder: 1,
            isPrimary: isFirst);

        var asset = await _dbContext.MediaAssets.FirstOrDefaultAsync(a => a.Id == mediaAssetId, cancellationToken);
        if (asset != null)
        {
            media.SetMediaUrl(_urlService.GetCardUrl(asset.ObjectKey));
        }

        _dbContext.ProductMedia.Add(media);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
