using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Application.Media.Models;
using Dreamflykit.Application.Seller.Interfaces;
using Dreamflykit.Application.Seller.Models;
using Dreamflykit.Domain.Media;
using Dreamflykit.Web.Areas.Seller.Models;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Seller.Controllers;

[Route("Seller/[controller]")]
public sealed class ProductsController : SellerBaseController
{
    private readonly ISellerPortalService _sellerPortalService;
    private readonly IMediaService _mediaService;

    public ProductsController(
        ISellerPortalService sellerPortalService,
        IMediaService mediaService)
    {
        _sellerPortalService = sellerPortalService;
        _mediaService = mediaService;
    }

    private async Task<Guid?> UploadProductMediaFileAsync(IFormFile? file, Guid productId, string altText, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return null;

        await using var stream = file.OpenReadStream();
        var request = new MediaUploadRequest
        {
            FileStream = stream,
            OriginalFileName = file.FileName,
            ContentType = file.ContentType,
            MediaType = MediaType.Product,
            OwnerId = productId,
            AltText = !string.IsNullOrWhiteSpace(altText) ? altText : Path.GetFileNameWithoutExtension(file.FileName),
            UploadedBy = CurrentUserId != Guid.Empty ? CurrentUserId : Guid.NewGuid()
        };

        var result = await _mediaService.UploadAsync(request, cancellationToken);
        return result.IsSuccess ? result.Asset?.Id : null;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] string? search,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var result = await _sellerPortalService.GetProductsAsync(CurrentUserId, search, status, cancellationToken);

        var model = new SellerProductListViewModel
        {
            Products = result.Products.Select(p => new SellerProductListItemViewModel
            {
                ProductId = p.ProductId,
                Name = p.Name,
                Slug = p.Slug,
                CategoryName = p.CategoryName,
                SubcategoryName = p.SubcategoryName,
                SellingPrice = p.SellingPrice,
                Mrp = p.Mrp,
                ImageUrl = p.ImageUrl,
                IsActive = p.IsActive,
                IsPromoted = p.IsPromoted,
                ApprovalStatus = p.ApprovalStatus,
                RejectionReason = p.RejectionReason,
                CreatedAtUtc = p.CreatedAtUtc
            }).ToList(),
            SearchTerm = search,
            StatusFilter = status,
            TotalCount = result.TotalCount,
            PendingCount = result.PendingCount,
            ApprovedCount = result.ApprovedCount,
            RejectedCount = result.RejectedCount,
            PromotedCount = result.PromotedCount
        };

        return View(model);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        ViewBag.Categories = await _sellerPortalService.GetAllowedCategoriesAsync(CurrentUserId, cancellationToken);
        return View(new SellerProductCreateViewModel());
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SellerProductCreateViewModel model, CancellationToken cancellationToken)
    {
        var allowedCategories = await _sellerPortalService.GetAllowedCategoriesAsync(CurrentUserId, cancellationToken);
        ViewBag.Categories = allowedCategories;

        if (model.CategoryId == Guid.Empty || !allowedCategories.Any(c => c.Id == model.CategoryId))
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Please select an authorized Category from your assigned list.");
        }

        var cleanSlug = (model.Slug ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(cleanSlug))
        {
            cleanSlug = (model.Name ?? string.Empty).Trim().ToLowerInvariant().Replace(" ", "-");
        }

        if (await _sellerPortalService.ProductSlugExistsAsync(cleanSlug, null, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Slug), "A product with this URL slug already exists. Please choose a unique slug.");
        }

        if (string.IsNullOrWhiteSpace(model.Description))
        {
            ModelState.AddModelError(nameof(model.Description), "Please enter a detailed description for this product.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Guid? uploadedAssetId = null;
        if (model.ImageFile != null && model.ImageFile.Length > 0)
        {
            uploadedAssetId = await UploadProductMediaFileAsync(model.ImageFile, Guid.NewGuid(), (model.Name ?? string.Empty).Trim(), cancellationToken);
        }

        var (_, productName) = await _sellerPortalService.CreateProductAsync(new SaveSellerProductCommand
        {
            SellerId = CurrentUserId,
            Name = model.Name ?? string.Empty,
            Slug = cleanSlug,
            CategoryId = model.CategoryId,
            SubcategoryId = model.SubcategoryId,
            ShortDescription = model.ShortDescription ?? string.Empty,
            Description = model.Description ?? string.Empty,
            UploadedMediaAssetId = uploadedAssetId,
            AltText = model.AltText
        }, cancellationToken);

        TempData["SuccessMessage"] = $"Product '{productName}' submitted successfully! It has been placed in the Super Admin review queue for pricing assignment and approval.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var product = await _sellerPortalService.GetProductForEditAsync(id, CurrentUserId, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        ViewBag.Categories = await _sellerPortalService.GetAllowedCategoriesAsync(CurrentUserId, cancellationToken);
        if (product.CategoryId != Guid.Empty)
        {
            ViewBag.Subcategories = await _sellerPortalService.GetActiveSubcategoriesAsync(product.CategoryId, cancellationToken);
        }

        var model = new SellerProductEditViewModel
        {
            ProductId = product.ProductId,
            Name = product.Name,
            Slug = product.Slug,
            CategoryId = product.CategoryId,
            SubcategoryId = product.SubcategoryId,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            ExistingImageUrl = product.ExistingImageUrl,
            ApprovalStatus = product.ApprovalStatus,
            RejectionReason = product.RejectionReason,
            CurrentSellingPrice = product.CurrentSellingPrice,
            CurrentMrp = product.CurrentMrp
        };

        return View(model);
    }

    [HttpPost("Edit/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, SellerProductEditViewModel model, CancellationToken cancellationToken)
    {
        var existing = await _sellerPortalService.GetProductForEditAsync(id, CurrentUserId, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        var allowedCategories = await _sellerPortalService.GetAllowedCategoriesAsync(CurrentUserId, cancellationToken);
        ViewBag.Categories = allowedCategories;

        if (model.CategoryId == Guid.Empty || !allowedCategories.Any(c => c.Id == model.CategoryId))
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Please select an authorized Category from your assigned list.");
        }

        var cleanSlug = (model.Slug ?? string.Empty).Trim().ToLowerInvariant();
        if (await _sellerPortalService.ProductSlugExistsAsync(cleanSlug, id, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Slug), "This URL slug is already taken by another product.");
        }

        if (string.IsNullOrWhiteSpace(model.Description))
        {
            ModelState.AddModelError(nameof(model.Description), "Please enter a detailed description for this product.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Guid? uploadedAssetId = null;
        if (model.NewImageFile != null && model.NewImageFile.Length > 0)
        {
            uploadedAssetId = await UploadProductMediaFileAsync(model.NewImageFile, id, model.Name.Trim(), cancellationToken);
        }

        var (found, productName) = await _sellerPortalService.UpdateProductAsync(new SaveSellerProductCommand
        {
            SellerId = CurrentUserId,
            ProductId = id,
            Name = model.Name,
            Slug = cleanSlug,
            CategoryId = model.CategoryId,
            SubcategoryId = model.SubcategoryId,
            ShortDescription = model.ShortDescription ?? string.Empty,
            Description = model.Description ?? string.Empty,
            UploadedMediaAssetId = uploadedAssetId,
            AltText = model.AltText
        }, cancellationToken);

        if (!found)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = $"Product '{productName}' updated successfully!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("PromoteAll")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PromoteAll(CancellationToken cancellationToken)
    {
        var count = await _sellerPortalService.PromoteAllAsync(CurrentUserId, cancellationToken);
        if (count == 0)
        {
            TempData["ErrorMessage"] = "You do not have any products to promote. Please add products first.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = $"⚡ All {count} of your products are now PROMOTED! They will display the featured promotional badge across Dreamflykit.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("TogglePromote/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePromote(Guid id, CancellationToken cancellationToken)
    {
        var (found, name, isPromoted) = await _sellerPortalService.TogglePromoteAsync(id, CurrentUserId, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = $"Product '{name}' is {(isPromoted ? "now Promoted" : "no longer Promoted")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var (found, deleted, message) = await _sellerPortalService.DeleteProductAsync(id, CurrentUserId, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Media/{id:guid}")]
    public async Task<IActionResult> Media(Guid id, CancellationToken cancellationToken)
    {
        var gallery = await _sellerPortalService.GetProductMediaAsync(id, CurrentUserId, cancellationToken);
        if (gallery is null)
        {
            return NotFound();
        }

        var model = new SellerProductMediaViewModel
        {
            ProductId = gallery.ProductId,
            ProductName = gallery.ProductName,
            MediaItems = gallery.MediaItems.Select(m => new SellerProductMediaItemViewModel
            {
                MediaId = m.MediaId,
                Url = m.Url,
                AltText = m.AltText,
                IsPrimary = m.IsPrimary
            }).ToList()
        };

        return View(model);
    }

    [HttpPost("UploadMedia/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadMedia(Guid id, IFormFile? file, string? altText, CancellationToken cancellationToken)
    {
        var (found, productName) = await _sellerPortalService.GetProductBasicInfoAsync(id, CurrentUserId, cancellationToken);
        if (!found || productName is null)
        {
            return NotFound();
        }

        if (file == null || file.Length == 0)
        {
            TempData["ErrorMessage"] = "Please select an image file to upload.";
            return RedirectToAction(nameof(Media), new { id });
        }

        var finalAlt = !string.IsNullOrWhiteSpace(altText) ? altText : productName;
        var assetId = await UploadProductMediaFileAsync(file, id, finalAlt, cancellationToken);
        if (assetId.HasValue)
        {
            await _sellerPortalService.AddMediaToProductAsync(id, assetId.Value, finalAlt, cancellationToken);
            TempData["SuccessMessage"] = "Photo uploaded and added to product gallery!";
        }
        else
        {
            TempData["ErrorMessage"] = "Failed to upload image. Please ensure it is a valid JPG/PNG/WebP file under 5MB.";
        }

        return RedirectToAction(nameof(Media), new { id });
    }
}
