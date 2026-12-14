using Dreamflykit.Application.Admin.Interfaces;
using Dreamflykit.Application.Admin.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Application.Media.Models;
using Dreamflykit.Domain.Media;
using Dreamflykit.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Route("Admin/[controller]")]
public sealed class ProductsController : AdminBaseController
{
    private readonly IAdminProductService _productService;
    private readonly IMediaService _mediaService;

    public ProductsController(
        IAdminProductService productService,
        IMediaService mediaService)
    {
        _productService = productService;
        _mediaService = mediaService;
    }

    private async Task<(Guid? AssetId, string? ErrorMessage)> UploadProductMediaFileAsync(IFormFile? file, Guid productId, string altText, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return (null, "No file selected.");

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
        return result.IsSuccess ? (result.Asset?.Id, null) : (null, result.ErrorMessage);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] string? search,
        [FromQuery] Guid? categoryId,
        [FromQuery] string? status,
        [FromQuery] Guid? sellerId,
        CancellationToken cancellationToken)
    {
        var result = await _productService.GetProductsAsync(search, categoryId, status, sellerId, cancellationToken);

        var products = result.Products.Select(p => new AdminProductListItemViewModel
        {
            ProductId = p.ProductId,
            Name = p.Name,
            Slug = p.Slug,
            CategoryName = p.CategoryName,
            SellingPrice = p.SellingPrice,
            Mrp = p.Mrp,
            ImageUrl = p.ImageUrl,
            IsActive = p.IsActive,
            IsFeatured = p.IsFeatured,
            IsPromoted = p.IsPromoted,
            ApprovalStatus = p.ApprovalStatus,
            SellerId = p.SellerId,
            SellerName = p.SellerName,
            RejectionReason = p.RejectionReason
        }).ToList();

        return View(new AdminProductListViewModel
        {
            Products = products,
            SearchTerm = search,
            CategoryId = categoryId,
            StatusFilter = status,
            TotalCount = result.TotalCount,
            PendingApprovalCount = result.PendingApprovalCount
        });
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        ViewBag.Categories = await _productService.GetCategoriesAsync(activeOnly: true, cancellationToken);

        return View(new AdminProductCreateViewModel
        {
            Sku = $"DFK-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(100, 999)}",
            IsActive = true
        });
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminProductCreateViewModel model, CancellationToken cancellationToken)
    {
        if (await _productService.ProductSlugExistsAsync(model.Slug, null, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Slug), "A product with this slug already exists.");
        }

        if (model.SellingPrice > model.Mrp)
        {
            ModelState.AddModelError(nameof(model.SellingPrice), "Selling price cannot exceed MRP.");
        }

        if (await _productService.VariantSkuExistsAsync(model.Sku, null, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Sku), "This SKU is already in use by another product variant.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _productService.GetCategoriesAsync(activeOnly: true, cancellationToken);
            if (model.CategoryId != Guid.Empty)
            {
                ViewBag.Subcategories = await _productService.GetSubcategoriesAsync(model.CategoryId, activeOnly: true, cancellationToken);
            }
            return View(model);
        }

        if (model.ImageFile != null && model.ImageFile.Length > 0)
        {
            var (uploadedAssetId, uploadError) = await UploadProductMediaFileAsync(model.ImageFile, Guid.NewGuid(), model.Name.Trim(), cancellationToken);
            if (uploadedAssetId.HasValue)
            {
                model.PrimaryMediaAssetId = uploadedAssetId.Value;
            }
            else
            {
                TempData["WarningMessage"] = $"Product created, but image upload failed: {uploadError}";
            }
        }

        var productId = await _productService.CreateProductAsync(new SaveAdminProductCommand
        {
            CategoryId = model.CategoryId,
            SubcategoryId = model.SubcategoryId,
            Name = model.Name,
            Slug = model.Slug,
            ShortDescription = model.ShortDescription,
            Description = model.Description,
            DisplayOrder = model.DisplayOrder,
            IsFeatured = model.IsFeatured,
            IsActive = model.IsActive,
            Sku = model.Sku,
            Mrp = model.Mrp,
            SellingPrice = model.SellingPrice,
            PrimaryMediaAssetId = model.PrimaryMediaAssetId
        }, cancellationToken);

        TempData["SuccessMessage"] = $"Product '{model.Name.Trim()}' created successfully! You can now manage its image gallery.";
        return RedirectToAction(nameof(Media), new { id = productId });
    }

    [HttpGet("Edit/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetProductForEditAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        ViewBag.Categories = await _productService.GetCategoriesAsync(activeOnly: false, cancellationToken);
        ViewBag.Subcategories = await _productService.GetSubcategoriesAsync(product.CategoryId, activeOnly: false, cancellationToken);

        var model = new AdminProductEditViewModel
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
            VariantId = product.VariantId,
            Sku = product.Sku,
            Mrp = product.Mrp,
            SellingPrice = product.SellingPrice,
            PrimaryMediaAssetId = product.PrimaryMediaAssetId,
            PrimaryImagePreviewUrl = product.PrimaryImagePreviewUrl
        };

        return View(model);
    }

    [HttpPost("Edit/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, AdminProductEditViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var existing = await _productService.GetProductForEditAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        if (await _productService.ProductSlugExistsAsync(model.Slug, id, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Slug), "Another product with this slug already exists.");
        }

        if (model.SellingPrice > model.Mrp)
        {
            ModelState.AddModelError(nameof(model.SellingPrice), "Selling price cannot exceed MRP.");
        }

        if (await _productService.VariantSkuExistsAsync(model.Sku, id, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Sku), "This SKU is already in use by another product.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _productService.GetCategoriesAsync(activeOnly: false, cancellationToken);
            ViewBag.Subcategories = await _productService.GetSubcategoriesAsync(model.CategoryId, activeOnly: false, cancellationToken);
            return View(model);
        }

        if (model.ImageFile != null && model.ImageFile.Length > 0)
        {
            var (uploadedAssetId, uploadError) = await UploadProductMediaFileAsync(model.ImageFile, id, model.Name.Trim(), cancellationToken);
            if (uploadedAssetId.HasValue)
            {
                model.PrimaryMediaAssetId = uploadedAssetId.Value;
            }
            else
            {
                TempData["WarningMessage"] = $"Product updated, but image upload failed: {uploadError}";
            }
        }

        await _productService.UpdateProductAsync(new SaveAdminProductCommand
        {
            Id = id,
            CategoryId = model.CategoryId,
            SubcategoryId = model.SubcategoryId,
            Name = model.Name,
            Slug = model.Slug,
            ShortDescription = model.ShortDescription,
            Description = model.Description,
            DisplayOrder = model.DisplayOrder,
            IsFeatured = model.IsFeatured,
            IsActive = model.IsActive,
            Sku = model.Sku,
            Mrp = model.Mrp,
            SellingPrice = model.SellingPrice,
            PrimaryMediaAssetId = model.PrimaryMediaAssetId
        }, cancellationToken);

        TempData["SuccessMessage"] = $"Product '{model.Name.Trim()}' updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Media/{id:guid}")]
    public async Task<IActionResult> Media(Guid id, CancellationToken cancellationToken)
    {
        var gallery = await _productService.GetProductMediaAsync(id, cancellationToken);
        if (gallery is null)
        {
            return NotFound();
        }

        var viewModel = new ProductMediaManagementViewModel
        {
            ProductId = gallery.ProductId,
            ProductName = gallery.ProductName,
            ProductSlug = gallery.ProductSlug,
            MediaItems = gallery.MediaItems.Select(m => new ProductMediaItemViewModel
            {
                ProductMediaId = m.ProductMediaId,
                MediaAssetId = m.MediaAssetId,
                Url = m.Url,
                AltText = m.AltText,
                DisplayOrder = m.DisplayOrder,
                IsPrimary = m.IsPrimary
            }).ToList()
        };

        return View(viewModel);
    }

    [HttpPost("AssignMedia")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignMedia(
        [FromForm] AssignProductMediaRequest request,
        CancellationToken cancellationToken)
    {
        var success = await _mediaService.AssignToProductAsync(
            request.ProductId,
            request.MediaAssetId,
            request.IsPrimary,
            request.DisplayOrder,
            CurrentUserId,
            cancellationToken);

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = success
            ? "Image assigned to product successfully."
            : "Failed to assign image.";

        return RedirectToAction(nameof(Media), new { id = request.ProductId });
    }

    [HttpPost("SetPrimaryMedia")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPrimaryMedia(
        [FromForm] Guid productId,
        [FromForm] Guid productMediaId,
        CancellationToken cancellationToken)
    {
        var success = await _mediaService.SetProductPrimaryMediaAsync(
            productId, productMediaId, CurrentUserId, cancellationToken);

        if (success)
        {
            TempData["SuccessMessage"] = "Primary image updated.";
        }

        return RedirectToAction(nameof(Media), new { id = productId });
    }

    [HttpPost("RemoveMedia")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMedia(
        [FromForm] Guid productId,
        [FromForm] Guid productMediaId,
        CancellationToken cancellationToken)
    {
        var success = await _mediaService.RemoveFromProductAsync(
            productMediaId, CurrentUserId, cancellationToken);

        if (success)
        {
            TempData["SuccessMessage"] = "Image removed from product.";
        }

        return RedirectToAction(nameof(Media), new { id = productId });
    }

    [HttpPost("UploadDirectMedia")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadDirectMedia(
        [FromForm] Guid productId,
        [FromForm] IFormFile? file,
        [FromForm] bool isPrimary,
        CancellationToken cancellationToken)
    {
        if (file != null && file.Length > 0)
        {
            var (found, productName, nextOrder) = await _productService.GetProductMediaUploadTargetAsync(productId, cancellationToken);
            if (found && productName != null)
            {
                var (assetId, errorMessage) = await UploadProductMediaFileAsync(file, productId, productName, cancellationToken);
                if (assetId.HasValue)
                {
                    await _mediaService.AssignToProductAsync(
                        productId,
                        assetId.Value,
                        isPrimary,
                        nextOrder,
                        CurrentUserId,
                        cancellationToken);

                    TempData["SuccessMessage"] = "Photo uploaded and attached to product gallery successfully.";
                    return RedirectToAction(nameof(Media), new { id = productId });
                }

                TempData["ErrorMessage"] = $"Upload failed: {errorMessage ?? "Could not process image file."}";
                return RedirectToAction(nameof(Media), new { id = productId });
            }
        }

        TempData["ErrorMessage"] = "Please select a valid image file to upload.";
        return RedirectToAction(nameof(Media), new { id = productId });
    }

    [HttpPost("ToggleStatus/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id, CancellationToken cancellationToken)
    {
        var (found, name, isActive) = await _productService.ToggleStatusAsync(id, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = $"Product '{name}' is now {(isActive ? "Active" : "Inactive")}.";
        return RedirectToAction("Index");
    }

    [HttpPost("ToggleFeatured/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFeatured(Guid id, CancellationToken cancellationToken)
    {
        var (found, name, isFeatured) = await _productService.ToggleFeaturedAsync(id, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = $"Product '{name}' is {(isFeatured ? "now Featured on Homepage showcase" : "removed from Featured showcase")}.";
        return RedirectToAction("Index");
    }

    [HttpGet("Review/{id:guid}")]
    public async Task<IActionResult> Review(Guid id, CancellationToken cancellationToken)
    {
        var review = await _productService.GetProductForReviewAsync(id, cancellationToken);
        if (review is null)
        {
            return NotFound();
        }

        var model = new AdminReviewProductViewModel
        {
            ProductId = review.ProductId,
            Name = review.Name,
            Slug = review.Slug,
            CategoryName = review.CategoryName,
            SubcategoryName = review.SubcategoryName,
            ShortDescription = review.ShortDescription,
            Description = review.Description,
            SellerId = review.SellerId,
            SellerName = review.SellerName,
            SellerEmail = review.SellerEmail,
            SellerPhone = review.SellerPhone,
            ApprovalStatus = review.ApprovalStatus,
            RejectionReason = review.RejectionReason,
            ImageUrl = review.ImageUrl,
            AdditionalImages = review.AdditionalImages,
            CreatedAtUtc = review.CreatedAtUtc,
            Mrp = review.Mrp,
            SellingPrice = review.SellingPrice,
            Sku = review.Sku,
            IsFeatured = review.IsFeatured
        };

        return View(model);
    }

    [HttpPost("ApprovePrice")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApprovePrice(AdminReviewProductViewModel model, CancellationToken cancellationToken)
    {
        if (model.SellingPrice <= 0)
        {
            ModelState.AddModelError(nameof(model.SellingPrice), "Selling price must be greater than zero.");
        }

        if (model.Mrp <= 0)
        {
            ModelState.AddModelError(nameof(model.Mrp), "MRP must be greater than zero.");
        }

        if (model.SellingPrice > model.Mrp)
        {
            ModelState.AddModelError(nameof(model.SellingPrice), "Selling price cannot exceed MRP.");
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please check the price inputs: MRP and Selling Price must be positive, and Selling Price cannot exceed MRP.";
            return RedirectToAction(nameof(Review), new { id = model.ProductId });
        }

        var (found, name) = await _productService.ApprovePriceAsync(
            model.ProductId,
            model.Mrp,
            model.SellingPrice,
            model.Sku,
            model.IsFeatured,
            CurrentUserId,
            cancellationToken);

        if (!found)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = $"Product '{name}' has been approved with price ₹{model.SellingPrice:N0} (MRP: ₹{model.Mrp:N0}) and is now LIVE on Dreamflykit!";
        return RedirectToAction(nameof(Index), new { status = "PendingApproval" });
    }

    [HttpPost("Reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject([FromForm] Guid productId, [FromForm] string reason, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["ErrorMessage"] = "Please provide a reason when rejecting a seller submission.";
            return RedirectToAction(nameof(Review), new { id = productId });
        }

        var (found, name) = await _productService.RejectProductAsync(productId, reason, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        TempData["WarningMessage"] = $"Product '{name}' was rejected. The seller has been notified with the feedback reason.";
        return RedirectToAction(nameof(Index));
    }
}
