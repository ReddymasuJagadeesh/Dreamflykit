using Dreamflykit.Application.Admin.Interfaces;
using Dreamflykit.Application.Admin.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Domain.Catalog;
using Dreamflykit.Infrastructure.Identity;
using Dreamflykit.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dreamflykit.Infrastructure.Admin;

public sealed class AdminProductService : IAdminProductService
{
    private readonly DreamflykitDbContext _dbContext;
    private readonly IMediaUrlService _urlService;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminProductService(
        DreamflykitDbContext dbContext,
        IMediaUrlService urlService,
        UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _urlService = urlService;
        _userManager = userManager;
    }

    public async Task<AdminProductListResult> GetProductsAsync(
        string? search,
        Guid? categoryId,
        string? status,
        Guid? sellerId,
        CancellationToken cancellationToken = default)
    {
        var pendingApprovalCount = await _dbContext.Products
            .CountAsync(p => p.ApprovalStatus == ProductApprovalStatus.PendingApproval, cancellationToken);

        var query = _dbContext.Products.AsNoTracking().AsQueryable();

        if (categoryId.HasValue) query = query.Where(p => p.CategoryId == categoryId.Value);
        if (sellerId.HasValue) query = query.Where(p => p.SellerId == sellerId.Value);

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status.Equals("PendingApproval", StringComparison.OrdinalIgnoreCase))
                query = query.Where(p => p.ApprovalStatus == ProductApprovalStatus.PendingApproval);
            else if (status.Equals("Approved", StringComparison.OrdinalIgnoreCase))
                query = query.Where(p => p.ApprovalStatus == ProductApprovalStatus.Approved);
            else if (status.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
                query = query.Where(p => p.ApprovalStatus == ProductApprovalStatus.Rejected);
            else if (status.Equals("SellerOnly", StringComparison.OrdinalIgnoreCase))
                query = query.Where(p => p.SellerId != null);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(p => p.Name.ToLower().Contains(term) || p.Slug.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var rawProducts = await query
            .OrderByDescending(p => p.ApprovalStatus == ProductApprovalStatus.PendingApproval)
            .ThenBy(p => p.DisplayOrder)
            .ThenBy(p => p.Name)
            .Take(100)
            .Select(p => new
            {
                ProductId = p.Id,
                Name = p.Name,
                Slug = p.Slug,
                SellerId = p.SellerId,
                ApprovalStatus = p.ApprovalStatus,
                IsPromoted = p.IsPromoted,
                RejectionReason = p.RejectionReason,
                CategoryName = _dbContext.Categories.Where(c => c.Id == p.CategoryId).Select(c => c.Name).FirstOrDefault() ?? "Uncategorized",
                SellingPrice = _dbContext.ProductVariants.Where(v => v.ProductId == p.Id && v.IsActive).OrderBy(v => v.SellingPrice).Select(v => v.SellingPrice).FirstOrDefault(),
                Mrp = _dbContext.ProductVariants.Where(v => v.ProductId == p.Id && v.IsActive).OrderBy(v => v.SellingPrice).Select(v => v.Mrp).FirstOrDefault(),
                MediaInfo = _dbContext.ProductMedia.Where(m => m.ProductId == p.Id && m.IsActive).OrderBy(m => m.DisplayOrder).Select(m => new { m.MediaUrl, m.MediaAssetId }).FirstOrDefault(),
                IsActive = p.IsActive,
                IsFeatured = p.IsFeatured
            })
            .ToListAsync(cancellationToken);

        var assetIds = rawProducts
            .Where(p => p.MediaInfo?.MediaAssetId != null)
            .Select(p => p.MediaInfo!.MediaAssetId!.Value)
            .Distinct()
            .ToList();

        var assetMap = await _dbContext.MediaAssets
            .AsNoTracking()
            .Where(a => assetIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => _urlService.GetThumbnailUrl(a.ObjectKey), cancellationToken);

        var rawSellerIds = rawProducts.Where(p => p.SellerId.HasValue).Select(p => p.SellerId!.Value).Distinct().ToList();
        var sellerMap = new Dictionary<Guid, string>();
        if (rawSellerIds.Count > 0)
        {
            sellerMap = await _dbContext.Users
                .AsNoTracking()
                .Where(u => rawSellerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => $"{u.FirstName} {u.LastName}".Trim(), cancellationToken);
        }

        var products = rawProducts.Select(p =>
        {
            string? imageUrl = null;
            if (p.MediaInfo != null)
            {
                if (p.MediaInfo.MediaAssetId.HasValue && assetMap.TryGetValue(p.MediaInfo.MediaAssetId.Value, out var cdnUrl))
                    imageUrl = cdnUrl;
                else if (!string.IsNullOrWhiteSpace(p.MediaInfo.MediaUrl))
                    imageUrl = p.MediaInfo.MediaUrl;
            }

            string? sellerName = null;
            if (p.SellerId.HasValue && sellerMap.TryGetValue(p.SellerId.Value, out var sName))
            {
                sellerName = sName;
            }

            return new AdminProductSummaryDto
            {
                ProductId = p.ProductId,
                Name = p.Name,
                Slug = p.Slug,
                CategoryName = p.CategoryName,
                SellingPrice = p.SellingPrice,
                Mrp = p.Mrp,
                ImageUrl = imageUrl,
                IsActive = p.IsActive,
                IsFeatured = p.IsFeatured,
                IsPromoted = p.IsPromoted,
                ApprovalStatus = p.ApprovalStatus,
                SellerId = p.SellerId,
                SellerName = sellerName,
                RejectionReason = p.RejectionReason
            };
        }).ToList();

        return new AdminProductListResult
        {
            Products = products,
            TotalCount = totalCount,
            PendingApprovalCount = pendingApprovalCount
        };
    }

    public Task<List<Category>> GetCategoriesAsync(bool activeOnly, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Categories.AsNoTracking();
        if (activeOnly) query = query.Where(c => c.IsActive);
        return query.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name).ToListAsync(cancellationToken);
    }

    public Task<List<Subcategory>> GetSubcategoriesAsync(Guid categoryId, bool activeOnly, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Subcategories.AsNoTracking().Where(s => s.CategoryId == categoryId);
        if (activeOnly) query = query.Where(s => s.IsActive);
        return query.OrderBy(s => s.DisplayOrder).ThenBy(s => s.Name).ToListAsync(cancellationToken);
    }

    public Task<bool> ProductSlugExistsAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        return excludeId.HasValue
            ? _dbContext.Products.AnyAsync(p => p.Id != excludeId.Value && p.Slug == normalized, cancellationToken)
            : _dbContext.Products.AnyAsync(p => p.Slug == normalized, cancellationToken);
    }

    public Task<bool> VariantSkuExistsAsync(string sku, Guid? excludeProductId = null, CancellationToken cancellationToken = default)
    {
        var normalized = sku.Trim().ToUpperInvariant();
        return excludeProductId.HasValue
            ? _dbContext.ProductVariants.AnyAsync(v => v.ProductId != excludeProductId.Value && v.Sku == normalized, cancellationToken)
            : _dbContext.ProductVariants.AnyAsync(v => v.Sku == normalized, cancellationToken);
    }

    public async Task<Guid> CreateProductAsync(SaveAdminProductCommand command, CancellationToken cancellationToken = default)
    {
        var product = new Product(
            command.CategoryId,
            command.Name.Trim(),
            command.Slug.Trim().ToLowerInvariant(),
            command.ShortDescription.Trim(),
            command.Description.Trim(),
            command.DisplayOrder);

        if (command.SubcategoryId.HasValue && command.SubcategoryId.Value != Guid.Empty)
        {
            product.SetSubcategory(command.SubcategoryId.Value);
        }

        if (command.IsFeatured) product.SetFeatured(true);
        if (!command.IsActive) product.Deactivate();

        _dbContext.Products.Add(product);

        var variant = new ProductVariant(
            product.Id,
            "Default",
            command.Sku.Trim().ToUpperInvariant(),
            command.Mrp,
            command.SellingPrice,
            isDefault: true);

        _dbContext.ProductVariants.Add(variant);

        if (command.PrimaryMediaAssetId.HasValue && command.PrimaryMediaAssetId.Value != Guid.Empty)
        {
            var media = new ProductMedia(
                product.Id,
                command.PrimaryMediaAssetId.Value,
                command.Name.Trim(),
                displayOrder: 0,
                isPrimary: true);

            var asset = await _dbContext.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == command.PrimaryMediaAssetId.Value, cancellationToken);
            if (asset != null)
            {
                media.SetMediaUrl(_urlService.GetCardUrl(asset.ObjectKey));
            }

            _dbContext.ProductMedia.Add(media);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return product.Id;
    }

    public async Task<AdminProductEditDto?> GetProductForEditAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null) return null;

        var variant = await _dbContext.ProductVariants
            .AsNoTracking()
            .Where(v => v.ProductId == id)
            .OrderByDescending(v => v.IsDefault)
            .FirstOrDefaultAsync(cancellationToken);

        var primaryMedia = await _dbContext.ProductMedia
            .AsNoTracking()
            .Where(m => m.ProductId == id && m.IsActive)
            .OrderByDescending(m => m.IsPrimary)
            .ThenBy(m => m.DisplayOrder)
            .FirstOrDefaultAsync(cancellationToken);

        string? previewUrl = null;
        if (primaryMedia?.MediaAssetId != null)
        {
            var asset = await _dbContext.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == primaryMedia.MediaAssetId.Value, cancellationToken);
            if (asset is not null) previewUrl = _urlService.GetThumbnailUrl(asset.ObjectKey);
        }
        else if (!string.IsNullOrWhiteSpace(primaryMedia?.MediaUrl))
        {
            previewUrl = primaryMedia.MediaUrl;
        }

        return new AdminProductEditDto
        {
            Id = product.Id,
            CategoryId = product.CategoryId,
            SubcategoryId = product.SubcategoryId,
            Name = product.Name,
            Slug = product.Slug,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            DisplayOrder = product.DisplayOrder,
            IsFeatured = product.IsFeatured,
            IsActive = product.IsActive,
            VariantId = variant?.Id ?? Guid.Empty,
            Sku = variant?.Sku ?? string.Empty,
            Mrp = variant?.Mrp ?? 0,
            SellingPrice = variant?.SellingPrice ?? 0,
            PrimaryMediaAssetId = primaryMedia?.MediaAssetId,
            PrimaryImagePreviewUrl = previewUrl
        };
    }

    public async Task<bool> UpdateProductAsync(SaveAdminProductCommand command, CancellationToken cancellationToken = default)
    {
        if (!command.Id.HasValue) return false;

        var product = await _dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == command.Id.Value, cancellationToken);

        if (product is null) return false;

        product.Update(
            command.CategoryId,
            command.Name.Trim(),
            command.Slug.Trim().ToLowerInvariant(),
            command.ShortDescription.Trim(),
            command.Description.Trim(),
            command.DisplayOrder);

        if (command.SubcategoryId.HasValue && command.SubcategoryId.Value != Guid.Empty)
            product.SetSubcategory(command.SubcategoryId.Value);
        else
            product.RemoveSubcategory();

        product.SetFeatured(command.IsFeatured);

        if (command.IsActive && !product.IsActive) product.Activate();
        else if (!command.IsActive && product.IsActive) product.Deactivate();

        var variant = await _dbContext.ProductVariants
            .Where(v => v.ProductId == command.Id.Value)
            .OrderByDescending(v => v.IsDefault)
            .FirstOrDefaultAsync(cancellationToken);

        if (variant is not null)
        {
            variant.Update(variant.Name, command.Sku.Trim().ToUpperInvariant(), command.Mrp, command.SellingPrice, variant.IsDefault);
        }
        else
        {
            _dbContext.ProductVariants.Add(new ProductVariant(
                product.Id,
                "Default",
                command.Sku.Trim().ToUpperInvariant(),
                command.Mrp,
                command.SellingPrice,
                isDefault: true));
        }

        if (command.PrimaryMediaAssetId.HasValue && command.PrimaryMediaAssetId.Value != Guid.Empty)
        {
            var existingMedia = await _dbContext.ProductMedia
                .Where(m => m.ProductId == command.Id.Value && m.MediaAssetId == command.PrimaryMediaAssetId.Value)
                .FirstOrDefaultAsync(cancellationToken);

            if (existingMedia is not null)
            {
                var allMedia = await _dbContext.ProductMedia.Where(m => m.ProductId == command.Id.Value).ToListAsync(cancellationToken);
                foreach (var m in allMedia)
                {
                    m.SetPrimary(m.Id == existingMedia.Id);
                }
            }
            else
            {
                var existingPrimaries = await _dbContext.ProductMedia.Where(m => m.ProductId == command.Id.Value && m.IsPrimary).ToListAsync(cancellationToken);
                foreach (var p in existingPrimaries)
                {
                    p.SetPrimary(false);
                }

                var newMedia = new ProductMedia(product.Id, command.PrimaryMediaAssetId.Value, command.Name.Trim(), displayOrder: 0, isPrimary: true);
                var asset = await _dbContext.MediaAssets
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.Id == command.PrimaryMediaAssetId.Value, cancellationToken);
                if (asset != null)
                {
                    newMedia.SetMediaUrl(_urlService.GetCardUrl(asset.ObjectKey));
                }
                _dbContext.ProductMedia.Add(newMedia);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<AdminProductMediaGalleryDto?> GetProductMediaAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null) return null;

        var mediaRecords = await _dbContext.ProductMedia
            .AsNoTracking()
            .Where(pm => pm.ProductId == id && pm.IsActive)
            .OrderBy(pm => pm.DisplayOrder)
            .ToListAsync(cancellationToken);

        var assetIds = mediaRecords.Where(m => m.MediaAssetId.HasValue).Select(m => m.MediaAssetId!.Value).Distinct().ToList();
        var assetMap = await _dbContext.MediaAssets
            .AsNoTracking()
            .Where(a => assetIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => _urlService.GetThumbnailUrl(a.ObjectKey), cancellationToken);

        var items = mediaRecords.Select(m => new AdminProductMediaItemDto
        {
            ProductMediaId = m.Id,
            MediaAssetId = m.MediaAssetId,
            Url = m.MediaAssetId.HasValue && assetMap.TryGetValue(m.MediaAssetId.Value, out var cdnUrl)
                ? cdnUrl
                : m.MediaUrl,
            AltText = m.AltText,
            DisplayOrder = m.DisplayOrder,
            IsPrimary = m.IsPrimary
        }).ToList();

        return new AdminProductMediaGalleryDto
        {
            ProductId = product.Id,
            ProductName = product.Name,
            ProductSlug = product.Slug,
            MediaItems = items
        };
    }

    public async Task<(bool Found, string? ProductName, int NextDisplayOrder)> GetProductMediaUploadTargetAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null) return (false, null, 0);

        var maxOrder = await _dbContext.ProductMedia
            .Where(m => m.ProductId == productId)
            .Select(m => (int?)m.DisplayOrder)
            .MaxAsync(cancellationToken) ?? 0;

        return (true, product.Name, maxOrder + 1);
    }

    public async Task<(bool Found, string? Name, bool IsActive)> ToggleStatusAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null) return (false, null, false);

        if (product.IsActive) product.Deactivate();
        else product.Activate();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, product.Name, product.IsActive);
    }

    public async Task<(bool Found, string? Name, bool IsFeatured)> ToggleFeaturedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null) return (false, null, false);

        product.SetFeatured(!product.IsFeatured);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, product.Name, product.IsFeatured);
    }

    public async Task<AdminReviewProductDto?> GetProductForReviewAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null) return null;

        var categoryName = await _dbContext.Categories
            .Where(c => c.Id == product.CategoryId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "Uncategorized";

        string? subcategoryName = null;
        if (product.SubcategoryId.HasValue)
        {
            subcategoryName = await _dbContext.Subcategories
                .Where(s => s.Id == product.SubcategoryId.Value)
                .Select(s => s.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        string? sellerName = null;
        string? sellerEmail = null;
        string? sellerPhone = null;
        if (product.SellerId.HasValue)
        {
            var sellerUser = await _userManager.FindByIdAsync(product.SellerId.Value.ToString());
            if (sellerUser != null)
            {
                sellerName = $"{sellerUser.FirstName} {sellerUser.LastName}".Trim();
                sellerEmail = sellerUser.Email;
                sellerPhone = sellerUser.PhoneNumber;
            }
        }

        var existingVariant = await _dbContext.ProductVariants
            .AsNoTracking()
            .Where(v => v.ProductId == id)
            .OrderByDescending(v => v.IsDefault)
            .FirstOrDefaultAsync(cancellationToken);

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

        string? primaryImageUrl = null;
        var additionalImages = new List<string>();

        foreach (var m in mediaList)
        {
            var url = "";
            if (m.MediaAssetId.HasValue && assetMap.TryGetValue(m.MediaAssetId.Value, out var cdnUrl))
                url = cdnUrl;
            else if (!string.IsNullOrWhiteSpace(m.MediaUrl))
                url = m.MediaUrl;

            if (!string.IsNullOrEmpty(url))
            {
                if (m.IsPrimary && primaryImageUrl == null) primaryImageUrl = url;
                else additionalImages.Add(url);
            }
        }

        if (primaryImageUrl == null && additionalImages.Count > 0)
        {
            primaryImageUrl = additionalImages[0];
            additionalImages.RemoveAt(0);
        }

        var suggestedSku = existingVariant?.Sku ?? $"DFK-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(1000, 9999)}";

        return new AdminReviewProductDto
        {
            ProductId = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            CategoryName = categoryName,
            SubcategoryName = subcategoryName,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            SellerId = product.SellerId,
            SellerName = sellerName,
            SellerEmail = sellerEmail,
            SellerPhone = sellerPhone,
            ApprovalStatus = product.ApprovalStatus,
            RejectionReason = product.RejectionReason,
            ImageUrl = primaryImageUrl,
            AdditionalImages = additionalImages,
            CreatedAtUtc = product.CreatedAtUtc,
            Mrp = existingVariant?.Mrp ?? 0,
            SellingPrice = existingVariant?.SellingPrice ?? 0,
            Sku = suggestedSku,
            IsFeatured = product.IsFeatured
        };
    }

    public async Task<(bool Found, string? Name)> ApprovePriceAsync(
        Guid productId,
        decimal mrp,
        decimal sellingPrice,
        string? sku,
        bool isFeatured,
        Guid reviewerUserId,
        CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null) return (false, null);

        var finalSku = !string.IsNullOrWhiteSpace(sku)
            ? sku.Trim().ToUpperInvariant()
            : $"DFK-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(1000, 9999)}";

        var existingVariant = await _dbContext.ProductVariants
            .FirstOrDefaultAsync(v => v.ProductId == product.Id, cancellationToken);

        if (existingVariant != null)
        {
            existingVariant.Update(existingVariant.Name, finalSku, mrp, sellingPrice, existingVariant.IsDefault);
            existingVariant.Activate();
        }
        else
        {
            _dbContext.ProductVariants.Add(new ProductVariant(
                product.Id,
                "Default",
                finalSku,
                mrp,
                sellingPrice,
                isDefault: true));
        }

        if (isFeatured) product.SetFeatured(true);

        product.Approve(reviewerUserId, DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return (true, product.Name);
    }

    public async Task<(bool Found, string? Name)> RejectProductAsync(
        Guid productId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null) return (false, null);

        product.Reject(reason);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, product.Name);
    }
}
