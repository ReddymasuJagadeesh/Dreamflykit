using Dreamflykit.Application.Admin.Interfaces;
using Dreamflykit.Application.Admin.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Application.Media.Models;
using Dreamflykit.Domain.Media;
using Dreamflykit.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Route("Admin/[controller]")]
public sealed class CategoriesController : AdminBaseController
{
    private readonly IAdminCategoryService _categoryService;
    private readonly IMediaService _mediaService;

    public CategoriesController(
        IAdminCategoryService categoryService,
        IMediaService mediaService)
    {
        _categoryService = categoryService;
        _mediaService = mediaService;
    }

    private async Task<(Guid? AssetId, string? ErrorMessage)> UploadMediaFileAsync(IFormFile? file, Guid ownerId, string altText, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return (null, "No file selected.");

        await using var stream = file.OpenReadStream();
        var request = new MediaUploadRequest
        {
            FileStream = stream,
            OriginalFileName = file.FileName,
            ContentType = file.ContentType,
            MediaType = MediaType.Category,
            OwnerId = ownerId,
            AltText = !string.IsNullOrWhiteSpace(altText) ? altText : Path.GetFileNameWithoutExtension(file.FileName),
            UploadedBy = CurrentUserId != Guid.Empty ? CurrentUserId : Guid.NewGuid()
        };

        var result = await _mediaService.UploadAsync(request, cancellationToken);
        return result.IsSuccess ? (result.Asset?.Id, null) : (null, result.ErrorMessage);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetAllAsync(cancellationToken);

        var categoryItems = categories.Select(c => new AdminCategoryItemViewModel
        {
            Id = c.Id,
            Name = c.Name,
            Slug = c.Slug,
            DisplayOrder = c.DisplayOrder,
            IsActive = c.IsActive,
            ImageMediaAssetId = c.ImageMediaAssetId,
            ImageUrl = c.ImageUrl,
            ProductCount = c.ProductCount,
            Subcategories = c.Subcategories.Select(s => new AdminSubcategoryItemViewModel
            {
                Id = s.Id,
                CategoryId = s.CategoryId,
                CategoryName = s.CategoryName,
                Name = s.Name,
                Slug = s.Slug,
                DisplayOrder = s.DisplayOrder,
                IsActive = s.IsActive,
                ImageMediaAssetId = s.ImageMediaAssetId,
                ImageUrl = s.ImageUrl,
                ProductCount = s.ProductCount
            }).ToList()
        }).ToList();

        return View(new AdminCategoryListViewModel { Categories = categoryItems });
    }

    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View(new AdminCategoryCreateViewModel());
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminCategoryCreateViewModel model, CancellationToken cancellationToken)
    {
        if (await _categoryService.CategorySlugExistsAsync(model.Slug, null, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Slug), "A category with this slug already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Guid? imageAssetId = (model.ImageMediaAssetId.HasValue && model.ImageMediaAssetId.Value != Guid.Empty)
            ? model.ImageMediaAssetId
            : null;

        if (model.ImageFile != null && model.ImageFile.Length > 0)
        {
            var (uploadedAssetId, uploadError) = await UploadMediaFileAsync(model.ImageFile, Guid.NewGuid(), model.Name.Trim(), cancellationToken);
            if (uploadedAssetId.HasValue)
            {
                imageAssetId = uploadedAssetId.Value;
            }
            else
            {
                TempData["WarningMessage"] = $"Category created, but image upload failed: {uploadError}";
            }
        }

        await _categoryService.CreateCategoryAsync(new SaveCategoryCommand
        {
            Name = model.Name,
            Slug = model.Slug,
            DisplayOrder = model.DisplayOrder,
            IsActive = true,
            ImageMediaAssetId = imageAssetId
        }, cancellationToken);

        TempData["SuccessMessage"] = $"Category '{model.Name.Trim()}' created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var category = await _categoryService.GetCategoryForEditAsync(id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        var model = new AdminCategoryEditViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Slug = category.Slug,
            DisplayOrder = category.DisplayOrder,
            IsActive = category.IsActive,
            ImageMediaAssetId = category.ImageMediaAssetId,
            ImagePreviewUrl = category.ImagePreviewUrl
        };

        return View(model);
    }

    [HttpPost("Edit/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, AdminCategoryEditViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var existing = await _categoryService.GetCategoryForEditAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        if (await _categoryService.CategorySlugExistsAsync(model.Slug, id, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Slug), "Another category with this slug already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Guid? imageAssetId = null;
        var clearWhenEmpty = false;

        if (model.ImageFile != null && model.ImageFile.Length > 0)
        {
            var (uploadedAssetId, uploadError) = await UploadMediaFileAsync(model.ImageFile, id, model.Name.Trim(), cancellationToken);
            if (uploadedAssetId.HasValue)
            {
                imageAssetId = uploadedAssetId.Value;
            }
            else
            {
                TempData["WarningMessage"] = $"Category updated, but image upload failed: {uploadError}";
            }
        }
        else if (model.ImageMediaAssetId.HasValue && model.ImageMediaAssetId.Value != Guid.Empty)
        {
            imageAssetId = model.ImageMediaAssetId.Value;
        }
        else if (model.ImageMediaAssetId.HasValue && model.ImageMediaAssetId.Value == Guid.Empty && model.ImageFile == null)
        {
            clearWhenEmpty = true;
        }

        await _categoryService.UpdateCategoryAsync(new SaveCategoryCommand
        {
            Id = id,
            Name = model.Name,
            Slug = model.Slug,
            DisplayOrder = model.DisplayOrder,
            IsActive = model.IsActive,
            ImageMediaAssetId = imageAssetId,
            ClearImageWhenEmpty = clearWhenEmpty
        }, cancellationToken);

        TempData["SuccessMessage"] = $"Category '{model.Name.Trim()}' updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Toggle/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(Guid id, CancellationToken cancellationToken)
    {
        var (found, name, isActive) = await _categoryService.ToggleCategoryAsync(id, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = isActive ? $"Category '{name}' activated." : $"Category '{name}' deactivated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var (found, deleted, message) = await _categoryService.DeleteCategoryAsync(id, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("UpdateDisplayOrder")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDisplayOrder([FromForm] Guid id, [FromForm] int displayOrder, CancellationToken cancellationToken)
    {
        if (displayOrder < 0)
        {
            TempData["ErrorMessage"] = "Display order cannot be negative.";
            return RedirectToAction(nameof(Index));
        }

        var (found, name) = await _categoryService.UpdateDisplayOrderAsync(id, displayOrder, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = $"Display order for '{name}' updated to {displayOrder}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("CreateSubcategory")]
    public async Task<IActionResult> CreateSubcategory([FromQuery] Guid? categoryId, CancellationToken cancellationToken)
    {
        ViewBag.Categories = await _categoryService.GetAllCategoryEntitiesAsync(cancellationToken);

        return View(new AdminSubcategoryCreateViewModel
        {
            CategoryId = categoryId ?? Guid.Empty
        });
    }

    [HttpPost("CreateSubcategory")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSubcategory(AdminSubcategoryCreateViewModel model, CancellationToken cancellationToken)
    {
        if (await _categoryService.SubcategorySlugExistsAsync(model.CategoryId, model.Slug, null, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Slug), "A subcategory with this slug already exists in this category.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _categoryService.GetAllCategoryEntitiesAsync(cancellationToken);
            return View(model);
        }

        Guid? imageAssetId = (model.ImageMediaAssetId.HasValue && model.ImageMediaAssetId.Value != Guid.Empty)
            ? model.ImageMediaAssetId
            : null;

        if (model.ImageFile != null && model.ImageFile.Length > 0)
        {
            var (uploadedAssetId, uploadError) = await UploadMediaFileAsync(model.ImageFile, Guid.NewGuid(), model.Name.Trim(), cancellationToken);
            if (uploadedAssetId.HasValue)
            {
                imageAssetId = uploadedAssetId.Value;
            }
            else
            {
                TempData["WarningMessage"] = $"Subcategory created, but image upload failed: {uploadError}";
            }
        }

        var name = await _categoryService.CreateSubcategoryAsync(new SaveSubcategoryCommand
        {
            CategoryId = model.CategoryId,
            Name = model.Name,
            Slug = model.Slug,
            DisplayOrder = model.DisplayOrder,
            IsActive = true,
            ImageMediaAssetId = imageAssetId
        }, cancellationToken);

        TempData["SuccessMessage"] = $"Subcategory '{name}' created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("EditSubcategory/{id:guid}")]
    public async Task<IActionResult> EditSubcategory(Guid id, CancellationToken cancellationToken)
    {
        var subcategory = await _categoryService.GetSubcategoryForEditAsync(id, cancellationToken);
        if (subcategory is null)
        {
            return NotFound();
        }

        ViewBag.Categories = await _categoryService.GetAllCategoryEntitiesAsync(cancellationToken);

        var model = new AdminSubcategoryEditViewModel
        {
            Id = subcategory.Id,
            CategoryId = subcategory.CategoryId,
            Name = subcategory.Name,
            Slug = subcategory.Slug,
            DisplayOrder = subcategory.DisplayOrder,
            IsActive = subcategory.IsActive,
            ImageMediaAssetId = subcategory.ImageMediaAssetId,
            ImagePreviewUrl = subcategory.ImagePreviewUrl
        };

        return View(model);
    }

    [HttpPost("EditSubcategory/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSubcategory(Guid id, AdminSubcategoryEditViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var existing = await _categoryService.GetSubcategoryForEditAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        if (await _categoryService.SubcategorySlugExistsAsync(model.CategoryId, model.Slug, id, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Slug), "Another subcategory with this slug already exists in this category.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _categoryService.GetAllCategoryEntitiesAsync(cancellationToken);
            return View(model);
        }

        Guid? imageAssetId = null;
        var clearWhenEmpty = false;

        if (model.ImageFile != null && model.ImageFile.Length > 0)
        {
            var (uploadedAssetId, uploadError) = await UploadMediaFileAsync(model.ImageFile, id, model.Name.Trim(), cancellationToken);
            if (uploadedAssetId.HasValue)
            {
                imageAssetId = uploadedAssetId.Value;
            }
            else
            {
                TempData["WarningMessage"] = $"Subcategory updated, but image upload failed: {uploadError}";
            }
        }
        else if (model.ImageMediaAssetId.HasValue && model.ImageMediaAssetId.Value != Guid.Empty)
        {
            imageAssetId = model.ImageMediaAssetId.Value;
        }
        else if (model.ImageMediaAssetId.HasValue && model.ImageMediaAssetId.Value == Guid.Empty && model.ImageFile == null)
        {
            clearWhenEmpty = true;
        }

        var (found, name) = await _categoryService.UpdateSubcategoryAsync(new SaveSubcategoryCommand
        {
            Id = id,
            CategoryId = model.CategoryId,
            Name = model.Name,
            Slug = model.Slug,
            DisplayOrder = model.DisplayOrder,
            IsActive = model.IsActive,
            ImageMediaAssetId = imageAssetId,
            ClearImageWhenEmpty = clearWhenEmpty
        }, cancellationToken);

        if (!found)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = $"Subcategory '{name}' updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("ToggleSubcategory/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleSubcategory(Guid id, CancellationToken cancellationToken)
    {
        var (found, name, isActive) = await _categoryService.ToggleSubcategoryAsync(id, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = isActive ? $"Subcategory '{name}' activated." : $"Subcategory '{name}' deactivated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("DeleteSubcategory/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSubcategory(Guid id, CancellationToken cancellationToken)
    {
        var (found, deleted, message) = await _categoryService.DeleteSubcategoryAsync(id, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("GetSubcategories")]
    public async Task<IActionResult> GetSubcategories([FromQuery] Guid categoryId, CancellationToken cancellationToken)
    {
        var subcategories = await _categoryService.GetActiveSubcategoryOptionsAsync(categoryId, cancellationToken);
        return Json(subcategories.Select(s => new { id = s.Id, name = s.Name }));
    }
}
