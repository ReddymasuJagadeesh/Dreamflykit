using Dreamflykit.Application.Content.Interfaces;
using Dreamflykit.Application.Content.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Application.Media.Models;
using Dreamflykit.Domain.Media;
using Dreamflykit.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Route("Admin/[controller]")]
public sealed class HeaderAdsController : AdminBaseController
{
    private readonly IHeaderAdAdminService _headerAdService;
    private readonly IMediaService _mediaService;
    private readonly IHubMediaUploadService _uploadService;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".svg", ".gif"
    };

    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp", "image/svg+xml", "image/gif"
    };

    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    public HeaderAdsController(
        IHeaderAdAdminService headerAdService,
        IMediaService mediaService,
        IHubMediaUploadService uploadService)
    {
        _headerAdService = headerAdService;
        _mediaService = mediaService;
        _uploadService = uploadService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var dto = await _headerAdService.GetAsync(cancellationToken);

        var model = new HeaderAdSpaceViewModel
        {
            Id = dto.Id,
            MediaAssetId = dto.MediaAssetId,
            CurrentImageUrl = dto.CurrentImageUrl,
            Title = dto.Title,
            Subtitle = dto.Subtitle,
            BadgeText = dto.BadgeText,
            RedirectUrl = dto.RedirectUrl,
            DisplayMode = dto.DisplayMode,
            OpenInNewTab = dto.OpenInNewTab,
            IsActive = dto.IsActive
        };

        return View(model);
    }

    [HttpPost("Save")]
    [HttpPost("SaveSlot")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        [FromForm] HeaderAdSpaceViewModel model,
        CancellationToken cancellationToken)
    {
        var cleanUrl = SanitizeUrl(model.RedirectUrl);
        if (string.IsNullOrWhiteSpace(cleanUrl))
        {
            ModelState.AddModelError(nameof(model.RedirectUrl), "Please enter a valid, safe URL (e.g. /study-abroad-hub or https://...).");
        }

        if (model.ImageFile != null && model.ImageFile.Length > 0)
        {
            if (model.ImageFile.Length > MaxFileSizeBytes)
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Image file size exceeds the 5MB limit.");
            }

            var extension = Path.GetExtension(model.ImageFile.FileName);
            if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Only image files (.jpg, .jpeg, .png, .webp, .svg, .gif) are allowed.");
            }

            if (!AllowedMimeTypes.Contains(model.ImageFile.ContentType))
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Invalid image MIME type.");
            }

            if (!await ValidateFileHeaderAsync(model.ImageFile, extension, cancellationToken))
            {
                ModelState.AddModelError(nameof(model.ImageFile), "File header validation failed. The file is not a valid image.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        var existing = await _headerAdService.GetAsync(cancellationToken);
        Guid? uploadedAssetId = model.RemoveExistingImage ? null : model.MediaAssetId;
        string? localSavedImagePath = null;

        if (model.ImageFile != null && model.ImageFile.Length > 0)
        {
            var ext = Path.GetExtension(model.ImageFile.FileName).ToLowerInvariant();
            try
            {
                await using var stream = model.ImageFile.OpenReadStream();
                var uploadRequest = new MediaUploadRequest
                {
                    FileStream = stream,
                    OriginalFileName = model.ImageFile.FileName,
                    ContentType = model.ImageFile.ContentType,
                    MediaType = MediaType.Banner,
                    OwnerId = existing.Id ?? Guid.NewGuid(),
                    AltText = model.Title,
                    UploadedBy = CurrentUserId
                };

                var uploadResult = await _mediaService.UploadAsync(uploadRequest, cancellationToken);
                if (uploadResult.IsSuccess && uploadResult.Asset != null)
                {
                    uploadedAssetId = uploadResult.Asset.Id;
                }
                else
                {
                    localSavedImagePath = await _uploadService.SaveLocalAssetAsync(["uploads", "ads"], "ad-space-", ext, stream, cancellationToken);
                }
            }
            catch
            {
                await using var fallbackStream = model.ImageFile.OpenReadStream();
                localSavedImagePath = await _uploadService.SaveLocalAssetAsync(["uploads", "ads"], "ad-space-", ext, fallbackStream, cancellationToken);
            }
        }

        await _headerAdService.SaveAsync(new SaveHeaderAdCommand
        {
            MediaAssetId = uploadedAssetId,
            RemoveExistingImage = model.RemoveExistingImage,
            LocalSavedImagePath = localSavedImagePath,
            Title = model.Title,
            Subtitle = model.Subtitle,
            BadgeText = model.BadgeText,
            RedirectUrl = cleanUrl ?? "/study-abroad-hub",
            DisplayMode = model.DisplayMode,
            OpenInNewTab = model.OpenInNewTab,
            IsActive = model.IsActive,
            ActorUserId = CurrentUserId
        }, cancellationToken);

        TempData["SuccessMessage"] = "Header Ad Space has been updated and published successfully!";
        return RedirectToAction(nameof(Index));
    }

    private static async Task<bool> ValidateFileHeaderAsync(IFormFile file, string extension, CancellationToken cancellationToken)
    {
        var ext = extension.ToLowerInvariant();
        if (ext == ".svg")
        {
            using var reader = new StreamReader(file.OpenReadStream());
            var buffer = new char[512];
            var read = await reader.ReadAsync(buffer, 0, buffer.Length);
            var content = new string(buffer, 0, read).Trim();
            return content.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) ||
                   content.Contains("<svg", StringComparison.OrdinalIgnoreCase);
        }

        byte[] header = new byte[12];
        await using (var stream = file.OpenReadStream())
        {
            var read = await stream.ReadAsync(header, 0, header.Length, cancellationToken);
            if (read < 4) return false;
        }

        if (ext is ".jpg" or ".jpeg")
            return header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;

        if (ext == ".png")
            return header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;

        if (ext == ".gif")
            return header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x38;

        if (ext == ".webp")
            return header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                   header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

        return true;
    }

    private static string? SanitizeUrl(string? rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl)) return null;

        var trimmed = rawUrl.Trim();

        if (trimmed.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("vbscript:", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (trimmed.StartsWith('/') && !trimmed.StartsWith("//") && !trimmed.StartsWith("/\\"))
        {
            return trimmed;
        }

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return trimmed;
        }

        if (trimmed.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
        {
            return "https://" + trimmed;
        }

        return null;
    }
}
