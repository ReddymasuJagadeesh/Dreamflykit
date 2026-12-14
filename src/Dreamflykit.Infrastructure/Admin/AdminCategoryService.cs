using Dreamflykit.Application.Admin.Interfaces;
using Dreamflykit.Application.Admin.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Domain.Catalog;
using Dreamflykit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dreamflykit.Infrastructure.Admin;

public sealed class AdminCategoryService : IAdminCategoryService
{
    private readonly DreamflykitDbContext _dbContext;
    private readonly IMediaUrlService _urlService;

    public AdminCategoryService(
        DreamflykitDbContext dbContext,
        IMediaUrlService urlService)
    {
        _dbContext = dbContext;
        _urlService = urlService;
    }

    public async Task<IReadOnlyList<AdminCategorySummaryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var subcategories = await _dbContext.Subcategories
            .AsNoTracking()
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Name)
            .ToListAsync(cancellationToken);

        var productCounts = await _dbContext.Products
            .AsNoTracking()
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);

        var subcategoryProductCounts = await _dbContext.Products
            .AsNoTracking()
            .Where(p => p.SubcategoryId.HasValue)
            .GroupBy(p => p.SubcategoryId!.Value)
            .Select(g => new { SubcategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.SubcategoryId, x => x.Count, cancellationToken);

        var assetIds = categories
            .Where(c => c.ImageMediaAssetId.HasValue)
            .Select(c => c.ImageMediaAssetId!.Value)
            .Union(subcategories.Where(s => s.ImageMediaAssetId.HasValue).Select(s => s.ImageMediaAssetId!.Value))
            .Distinct()
            .ToList();

        var assetMap = await _dbContext.MediaAssets
            .AsNoTracking()
            .Where(a => assetIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => _urlService.GetThumbnailUrl(a.ObjectKey), cancellationToken);

        return categories.Select(c => new AdminCategorySummaryDto
        {
            Id = c.Id,
            Name = c.Name,
            Slug = c.Slug,
            DisplayOrder = c.DisplayOrder,
            IsActive = c.IsActive,
            ImageMediaAssetId = c.ImageMediaAssetId,
            ImageUrl = c.ImageMediaAssetId.HasValue && assetMap.TryGetValue(c.ImageMediaAssetId.Value, out var url) ? url : null,
            ProductCount = productCounts.TryGetValue(c.Id, out var count) ? count : 0,
            Subcategories = subcategories
                .Where(s => s.CategoryId == c.Id)
                .Select(s => new AdminSubcategorySummaryDto
                {
                    Id = s.Id,
                    CategoryId = s.CategoryId,
                    CategoryName = c.Name,
                    Name = s.Name,
                    Slug = s.Slug,
                    DisplayOrder = s.DisplayOrder,
                    IsActive = s.IsActive,
                    ImageMediaAssetId = s.ImageMediaAssetId,
                    ImageUrl = s.ImageMediaAssetId.HasValue && assetMap.TryGetValue(s.ImageMediaAssetId.Value, out var subUrl) ? subUrl : null,
                    ProductCount = subcategoryProductCounts.TryGetValue(s.Id, out var subCount) ? subCount : 0
                }).ToList()
        }).ToList();
    }

    public Task<List<Category>> GetAllCategoryEntitiesAsync(CancellationToken cancellationToken = default)
        => _dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

    public Task<bool> CategorySlugExistsAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        return excludeId.HasValue
            ? _dbContext.Categories.AnyAsync(c => c.Id != excludeId.Value && c.Slug == normalized, cancellationToken)
            : _dbContext.Categories.AnyAsync(c => c.Slug == normalized, cancellationToken);
    }

    public async Task<Guid> CreateCategoryAsync(SaveCategoryCommand command, CancellationToken cancellationToken = default)
    {
        var category = new Category(
            command.Name.Trim(),
            command.Slug.Trim().ToLowerInvariant(),
            command.DisplayOrder);

        if (command.ImageMediaAssetId.HasValue && command.ImageMediaAssetId.Value != Guid.Empty)
        {
            category.SetImage(command.ImageMediaAssetId.Value);
        }

        _dbContext.Categories.Add(category);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return category.Id;
    }

    public async Task<AdminCategoryDetailsDto?> GetCategoryForEditAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (category is null) return null;

        string? previewUrl = null;
        if (category.ImageMediaAssetId.HasValue)
        {
            var asset = await _dbContext.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == category.ImageMediaAssetId.Value, cancellationToken);
            if (asset is not null)
            {
                previewUrl = _urlService.GetThumbnailUrl(asset.ObjectKey);
            }
        }

        return new AdminCategoryDetailsDto
        {
            Id = category.Id,
            Name = category.Name,
            Slug = category.Slug,
            DisplayOrder = category.DisplayOrder,
            IsActive = category.IsActive,
            ImageMediaAssetId = category.ImageMediaAssetId,
            ImagePreviewUrl = previewUrl
        };
    }

    public async Task<bool> UpdateCategoryAsync(SaveCategoryCommand command, CancellationToken cancellationToken = default)
    {
        if (!command.Id.HasValue) return false;

        var category = await _dbContext.Categories
            .FirstOrDefaultAsync(c => c.Id == command.Id.Value, cancellationToken);

        if (category is null) return false;

        category.Update(command.Name.Trim(), command.Slug.Trim().ToLowerInvariant(), command.DisplayOrder);

        if (command.ImageMediaAssetId.HasValue && command.ImageMediaAssetId.Value != Guid.Empty)
        {
            category.SetImage(command.ImageMediaAssetId.Value);
        }
        else if (command.ClearImageWhenEmpty)
        {
            category.RemoveImage();
        }

        if (command.IsActive && !category.IsActive) category.Activate();
        else if (!command.IsActive && category.IsActive) category.Deactivate();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<(bool Found, string? Name, bool IsActive)> ToggleCategoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories.FindAsync(new object[] { id }, cancellationToken);
        if (category is null) return (false, null, false);

        if (category.IsActive) category.Deactivate();
        else category.Activate();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, category.Name, category.IsActive);
    }

    public async Task<(bool Found, bool Deleted, string? Message)> DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories.FindAsync(new object[] { id }, cancellationToken);
        if (category is null) return (false, false, null);

        var productCount = await _dbContext.Products.CountAsync(p => p.CategoryId == id, cancellationToken);
        if (productCount > 0)
        {
            return (true, false, $"Cannot delete category '{category.Name}' because it contains {productCount} product(s). Please reassign or delete these products first.");
        }

        var subcategories = await _dbContext.Subcategories
            .Where(s => s.CategoryId == id)
            .ToListAsync(cancellationToken);
        if (subcategories.Count > 0)
        {
            _dbContext.Subcategories.RemoveRange(subcategories);
        }

        _dbContext.Categories.Remove(category);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, true, $"Category '{category.Name}' was deleted successfully.");
    }

    public async Task<(bool Found, string? Name)> UpdateDisplayOrderAsync(Guid id, int displayOrder, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories.FindAsync(new object[] { id }, cancellationToken);
        if (category is null) return (false, null);

        category.Update(category.Name, category.Slug, displayOrder);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, category.Name);
    }

    public Task<bool> SubcategorySlugExistsAsync(Guid categoryId, string slug, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        return excludeId.HasValue
            ? _dbContext.Subcategories.AnyAsync(s => s.Id != excludeId.Value && s.CategoryId == categoryId && s.Slug == normalized, cancellationToken)
            : _dbContext.Subcategories.AnyAsync(s => s.CategoryId == categoryId && s.Slug == normalized, cancellationToken);
    }

    public async Task<string> CreateSubcategoryAsync(SaveSubcategoryCommand command, CancellationToken cancellationToken = default)
    {
        var subcategory = new Subcategory(
            command.CategoryId,
            command.Name.Trim(),
            command.Slug.Trim().ToLowerInvariant(),
            command.DisplayOrder);

        if (command.ImageMediaAssetId.HasValue && command.ImageMediaAssetId.Value != Guid.Empty)
        {
            subcategory.SetImage(command.ImageMediaAssetId.Value);
        }

        _dbContext.Subcategories.Add(subcategory);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return subcategory.Name;
    }

    public async Task<AdminSubcategoryDetailsDto?> GetSubcategoryForEditAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var subcategory = await _dbContext.Subcategories
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (subcategory is null) return null;

        string? previewUrl = null;
        if (subcategory.ImageMediaAssetId.HasValue)
        {
            var asset = await _dbContext.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == subcategory.ImageMediaAssetId.Value, cancellationToken);
            if (asset is not null)
            {
                previewUrl = _urlService.GetThumbnailUrl(asset.ObjectKey);
            }
        }

        return new AdminSubcategoryDetailsDto
        {
            Id = subcategory.Id,
            CategoryId = subcategory.CategoryId,
            Name = subcategory.Name,
            Slug = subcategory.Slug,
            DisplayOrder = subcategory.DisplayOrder,
            IsActive = subcategory.IsActive,
            ImageMediaAssetId = subcategory.ImageMediaAssetId,
            ImagePreviewUrl = previewUrl
        };
    }

    public async Task<(bool Found, string? Name)> UpdateSubcategoryAsync(SaveSubcategoryCommand command, CancellationToken cancellationToken = default)
    {
        if (!command.Id.HasValue) return (false, null);

        var subcategory = await _dbContext.Subcategories
            .FirstOrDefaultAsync(s => s.Id == command.Id.Value, cancellationToken);

        if (subcategory is null) return (false, null);

        subcategory.Update(command.Name.Trim(), command.Slug.Trim().ToLowerInvariant(), command.DisplayOrder);

        if (command.ImageMediaAssetId.HasValue && command.ImageMediaAssetId.Value != Guid.Empty)
        {
            subcategory.SetImage(command.ImageMediaAssetId.Value);
        }
        else if (command.ClearImageWhenEmpty)
        {
            subcategory.RemoveImage();
        }

        if (command.IsActive && !subcategory.IsActive) subcategory.Activate();
        else if (!command.IsActive && subcategory.IsActive) subcategory.Deactivate();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, subcategory.Name);
    }

    public async Task<(bool Found, string? Name, bool IsActive)> ToggleSubcategoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var subcategory = await _dbContext.Subcategories.FindAsync(new object[] { id }, cancellationToken);
        if (subcategory is null) return (false, null, false);

        if (subcategory.IsActive) subcategory.Deactivate();
        else subcategory.Activate();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, subcategory.Name, subcategory.IsActive);
    }

    public async Task<(bool Found, bool Deleted, string? Message)> DeleteSubcategoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var subcategory = await _dbContext.Subcategories.FindAsync(new object[] { id }, cancellationToken);
        if (subcategory is null) return (false, false, null);

        var productCount = await _dbContext.Products.CountAsync(p => p.SubcategoryId == id, cancellationToken);
        if (productCount > 0)
        {
            return (true, false, $"Cannot delete subcategory '{subcategory.Name}' because it is assigned to {productCount} product(s).");
        }

        _dbContext.Subcategories.Remove(subcategory);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, true, $"Subcategory '{subcategory.Name}' was deleted successfully.");
    }

    public async Task<IReadOnlyList<(Guid Id, string Name)>> GetActiveSubcategoryOptionsAsync(Guid categoryId, CancellationToken cancellationToken = default)
    {
        var list = await _dbContext.Subcategories
            .AsNoTracking()
            .Where(s => s.CategoryId == categoryId && s.IsActive)
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Name)
            .Select(s => new { s.Id, s.Name })
            .ToListAsync(cancellationToken);

        return list.Select(s => (s.Id, s.Name)).ToList();
    }
}
