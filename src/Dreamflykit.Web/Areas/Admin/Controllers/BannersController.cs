using Dreamflykit.Application.Content.Interfaces;
using Dreamflykit.Application.Content.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Application.Media.Models;
using Dreamflykit.Domain.Media;
using Dreamflykit.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Route("Admin/[controller]")]
public sealed class BannersController : AdminBaseController
{
    private readonly IBannerAdminService _bannerService;
    private readonly IHeroSliderSettingsService _sliderSettingsService;
    private readonly IMediaService _mediaService;

    public BannersController(
        IBannerAdminService bannerService,
        IHeroSliderSettingsService sliderSettingsService,
        IMediaService mediaService)
    {
        _bannerService = bannerService;
        _sliderSettingsService = sliderSettingsService;
        _mediaService = mediaService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var (banners, activeLiveCount, settings) = await _bannerService.GetAllAsync(cancellationToken);

        var dtoList = banners.Select(b => new BannerItemDto
        {
            Id = b.Id,
            MediaAssetId = b.MediaAssetId ?? Guid.Empty,
            ImageUrl = b.ImageUrl ?? string.Empty,
            Title = b.Title,
            Subtitle = b.Subtitle,
            CtaText = b.CtaText,
            CtaUrl = b.CtaUrl,
            DisplayOrder = b.DisplayOrder,
            IsActive = b.IsActive,
            IsPublished = b.IsPublished,
            StartDateUtc = b.StartDateUtc,
            EndDateUtc = b.EndDateUtc,
            IsLiveInHero = b.IsLiveInHero
        }).ToList();

        return View(new BannerListViewModel
        {
            Banners = dtoList,
            MaxLiveSlides = 12,
            ActiveLiveCount = activeLiveCount,
            SlideDurationSeconds = settings.SlideDurationSeconds,
            AutoPlay = settings.AutoPlay
        });
    }

    [HttpPost("UpdateTimeframe")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateTimeframe([FromForm] int slideDurationSeconds, [FromForm] bool autoPlay, CancellationToken cancellationToken)
    {
        var clamped = Math.Clamp(slideDurationSeconds, 2, 30);
        await _sliderSettingsService.SaveSettingsAsync(clamped, autoPlay, cancellationToken);
        TempData["SuccessMessage"] = $"Homepage hero slide timeframe set to {clamped} seconds (Auto-play: {(autoPlay ? "Enabled" : "Disabled")}).";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var nextOrder = await _bannerService.GetNextDisplayOrderAsync(cancellationToken);
        return View(new BannerEditViewModel
        {
            DisplayOrder = nextOrder,
            IsActive = true,
            IsPublished = true,
            CtaText = "Shop Now",
            CtaUrl = "/Kits/FindMyKit"
        });
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromForm] BannerEditViewModel model,
        CancellationToken cancellationToken)
    {
        if (model.ImageFile is { Length: > 0 })
        {
            await using var stream = model.ImageFile.OpenReadStream();
            var uploadRequest = new MediaUploadRequest
            {
                FileStream = stream,
                OriginalFileName = model.ImageFile.FileName,
                ContentType = model.ImageFile.ContentType,
                MediaType = MediaType.Banner,
                OwnerId = Guid.NewGuid(),
                AltText = model.Title,
                UploadedBy = CurrentUserId
            };

            var uploadResult = await _mediaService.UploadAsync(uploadRequest, cancellationToken);
            if (!uploadResult.IsSuccess)
            {
                ModelState.AddModelError(nameof(model.ImageFile), uploadResult.ErrorMessage ?? "Image upload failed.");
                return View(model);
            }

            model.MediaAssetId = uploadResult.Asset!.Id;
        }

        if (model.MediaAssetId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(model.ImageFile), "Please upload a slide banner image or choose one from the Media Library.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await _bannerService.CreateAsync(new SaveBannerCommand
        {
            MediaAssetId = model.MediaAssetId,
            Title = model.Title,
            Subtitle = model.Subtitle,
            CtaText = model.CtaText,
            CtaUrl = model.CtaUrl,
            DisplayOrder = model.DisplayOrder,
            IsActive = model.IsActive,
            IsPublished = model.IsPublished,
            StartDateUtc = model.StartDateUtc,
            EndDateUtc = model.EndDateUtc,
            ActorUserId = CurrentUserId
        }, cancellationToken);

        TempData["SuccessMessage"] = "Homepage slide created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var banner = await _bannerService.GetByIdAsync(id, cancellationToken);
        if (banner is null)
        {
            return NotFound();
        }

        var model = new BannerEditViewModel
        {
            Id = banner.Id,
            MediaAssetId = banner.MediaAssetId ?? Guid.Empty,
            CurrentImageUrl = banner.ImageUrl,
            Title = banner.Title,
            Subtitle = banner.Subtitle,
            CtaText = banner.CtaText,
            CtaUrl = banner.CtaUrl,
            DisplayOrder = banner.DisplayOrder,
            IsActive = banner.IsActive,
            IsPublished = banner.IsPublished,
            StartDateUtc = banner.StartDateUtc,
            EndDateUtc = banner.EndDateUtc
        };

        return View(model);
    }

    [HttpPost("Edit/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        [FromForm] BannerEditViewModel model,
        CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var existing = await _bannerService.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        if (model.ImageFile is { Length: > 0 })
        {
            await using var stream = model.ImageFile.OpenReadStream();
            var uploadRequest = new MediaUploadRequest
            {
                FileStream = stream,
                OriginalFileName = model.ImageFile.FileName,
                ContentType = model.ImageFile.ContentType,
                MediaType = MediaType.Banner,
                OwnerId = existing.Id,
                AltText = model.Title,
                UploadedBy = CurrentUserId
            };

            var uploadResult = await _mediaService.UploadAsync(uploadRequest, cancellationToken);
            if (!uploadResult.IsSuccess)
            {
                ModelState.AddModelError(nameof(model.ImageFile), uploadResult.ErrorMessage ?? "Image upload failed.");
                return View(model);
            }

            model.MediaAssetId = uploadResult.Asset!.Id;
        }
        else if (model.MediaAssetId == Guid.Empty && existing.MediaAssetId.HasValue)
        {
            model.MediaAssetId = existing.MediaAssetId.Value;
        }

        if (model.MediaAssetId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(model.ImageFile), "Please upload an image or choose one from the Media Library.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await _bannerService.UpdateAsync(new SaveBannerCommand
        {
            Id = id,
            MediaAssetId = model.MediaAssetId,
            Title = model.Title,
            Subtitle = model.Subtitle,
            CtaText = model.CtaText,
            CtaUrl = model.CtaUrl,
            DisplayOrder = model.DisplayOrder,
            IsActive = model.IsActive,
            IsPublished = model.IsPublished,
            StartDateUtc = model.StartDateUtc,
            EndDateUtc = model.EndDateUtc,
            ActorUserId = CurrentUserId
        }, cancellationToken);

        TempData["SuccessMessage"] = "Homepage slide updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("ToggleActive/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id, CancellationToken cancellationToken)
    {
        var (found, title, isActive) = await _bannerService.ToggleActiveAsync(id, cancellationToken);
        if (!found) return NotFound();

        TempData["SuccessMessage"] = $"Slide '{title}' is now {(isActive ? "Active" : "Inactive")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!await _bannerService.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Homepage slide removed successfully.";
        return RedirectToAction(nameof(Index));
    }
}
