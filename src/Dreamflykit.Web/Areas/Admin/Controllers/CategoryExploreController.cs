using Dreamflykit.Application.CategoryExplore.Interfaces;
using Dreamflykit.Application.CategoryExplore.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Application.Media.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "SuperAdmin,Admin")]
[Route("Admin/[controller]")]
public sealed class CategoryExploreController : AdminBaseController
{
    private readonly ICategoryExploreService _categoryExploreService;
    private readonly IMediaService _mediaService;
    private readonly IMediaUrlService _urlService;
    private readonly ILogger<CategoryExploreController> _logger;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".svg", ".gif"
    };

    private const long MaxFileSizeBytes = 25 * 1024 * 1024; // 25 MB

    public CategoryExploreController(
        ICategoryExploreService categoryExploreService,
        IMediaService mediaService,
        IMediaUrlService urlService,
        ILogger<CategoryExploreController> logger)
    {
        _categoryExploreService = categoryExploreService ?? throw new ArgumentNullException(nameof(categoryExploreService));
        _mediaService = mediaService ?? throw new ArgumentNullException(nameof(mediaService));
        _urlService = urlService ?? throw new ArgumentNullException(nameof(urlService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] string? hubSlug = null,
        CancellationToken cancellationToken = default)
    {
        ViewData["Title"] = "Universal Category Explore Management";

        var registry = await _categoryExploreService.GetAllHubsAsync(cancellationToken);
        var activeSlug = !string.IsNullOrWhiteSpace(hubSlug) ? hubSlug.Trim().ToLowerInvariant() : "study-essentials";
        var activeHub = registry.GetHub(activeSlug) ?? registry.Hubs.Values.FirstOrDefault();

        ViewBag.ActiveHubSlug = activeHub?.HubSlug ?? activeSlug;
        ViewBag.AllHubs = registry.Hubs.Values.OrderBy(h => h.HubName).ToList();

        return View(activeHub);
    }

    [HttpPost("Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        [FromBody] CategoryExploreHubDto? jsonModel,
        [FromForm] CategoryExploreHubDto? formModel,
        CancellationToken cancellationToken = default)
    {
        var model = jsonModel ?? formModel;
        if (model == null || string.IsNullOrWhiteSpace(model.HubSlug))
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || Request.ContentType?.Contains("application/json") == true)
            {
                return Json(new { success = false, message = "Invalid category explore payload received." });
            }
            TempData["ErrorMessage"] = "Invalid category explore payload received.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var success = await _categoryExploreService.SaveHubAsync(model, cancellationToken);
            if (!success)
            {
                return Json(new { success = false, message = "Failed to persist category explore hub configuration." });
            }

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || Request.ContentType?.Contains("application/json") == true)
            {
                return Json(new { success = true, message = $"Category explore settings for '{model.HubName}' saved successfully." });
            }

            TempData["SuccessMessage"] = $"Category explore settings for '{model.HubName}' saved successfully.";
            return RedirectToAction(nameof(Index), new { hubSlug = model.HubSlug });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving CategoryExploreHub '{HubSlug}'", model.HubSlug);
            return Json(new { success = false, message = "An error occurred while saving: " + ex.Message });
        }
    }

    [HttpPost("UploadImage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadImage(
        IFormFile? file,
        [FromQuery] string? hubSlug = null,
        [FromQuery] string? targetField = null,
        CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
        {
            return Json(new { success = false, message = "No file was uploaded." });
        }

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
        {
            return Json(new { success = false, message = $"Unsupported file format. Allowed: {string.Join(", ", AllowedExtensions)}" });
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return Json(new { success = false, message = "File size exceeds the 25 MB limit." });
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var uploadRequest = new MediaUploadRequest
            {
                FileStream = stream,
                OriginalFileName = file.FileName,
                ContentType = file.ContentType,
                MediaType = Dreamflykit.Domain.Media.MediaType.Banner,
                OwnerId = CurrentUserId,
                AltText = $"Category Explore Asset {hubSlug}",
                UploadedBy = CurrentUserId
            };

            var uploadResult = await _mediaService.UploadAsync(uploadRequest, cancellationToken);
            if (uploadResult.IsSuccess && uploadResult.Asset != null)
            {
                var publicUrl = _urlService.GetUrl(uploadResult.Asset.ObjectKey);
                return Json(new
                {
                    success = true,
                    url = publicUrl,
                    mediaId = uploadResult.Asset.Id,
                    targetField = targetField,
                    message = "Media uploaded successfully."
                });
            }

            return Json(new { success = false, message = uploadResult.ErrorMessage ?? "Media upload failed." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload image for Category Explore hub '{HubSlug}'", hubSlug);
            return Json(new { success = false, message = "Upload failed: " + ex.Message });
        }
    }

    [HttpPost("ResetDefaults")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetDefaults(
        [FromQuery] string? hubSlug = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var success = await _categoryExploreService.ResetHubDefaultsAsync(hubSlug, cancellationToken);
            if (!success)
            {
                return Json(new { success = false, message = "Failed to reset defaults." });
            }

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || Request.ContentType?.Contains("application/json") == true)
            {
                return Json(new { success = true, message = $"Explore settings for {(string.IsNullOrWhiteSpace(hubSlug) ? "all hubs" : hubSlug)} reset to defaults." });
            }

            TempData["SuccessMessage"] = "Reset to factory defaults completed.";
            return RedirectToAction(nameof(Index), new { hubSlug });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resetting CategoryExplore defaults for '{HubSlug}'", hubSlug);
            return Json(new { success = false, message = "Reset failed: " + ex.Message });
        }
    }
}
