using Dreamflykit.Application.Content.Interfaces;
using Dreamflykit.Application.Content.Models;
using Dreamflykit.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Route("Admin/[controller]")]
public sealed class LandingPagesController : AdminBaseController
{
    private readonly ILandingPageService _landingPageService;

    public LandingPagesController(ILandingPageService landingPageService)
    {
        _landingPageService = landingPageService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var pages = await _landingPageService.GetAllAsync(cancellationToken);

        var dtoList = pages.Select(p => new LandingPageItemDto
        {
            Id = p.Id,
            Title = p.Title,
            Slug = p.Slug,
            HeroMediaAssetId = p.HeroMediaAssetId,
            HeroImageUrl = p.HeroImageUrl,
            Status = p.Status,
            StartDateUtc = p.StartDateUtc,
            EndDateUtc = p.EndDateUtc
        }).ToList();

        return View(new LandingPageListViewModel { LandingPages = dtoList });
    }

    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View(new LandingPageEditViewModel());
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromForm] LandingPageEditViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await _landingPageService.SlugExistsAsync(model.Slug, null, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Slug), "A landing page with this slug already exists.");
            return View(model);
        }

        await _landingPageService.CreateAsync(new SaveLandingPageCommand
        {
            Title = model.Title,
            Slug = model.Slug,
            HeroMediaAssetId = model.HeroMediaAssetId,
            Status = model.Status,
            StartDateUtc = model.StartDateUtc,
            EndDateUtc = model.EndDateUtc,
            ActorUserId = CurrentUserId
        }, cancellationToken);

        TempData["SuccessMessage"] = "Landing page created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var page = await _landingPageService.GetByIdAsync(id, cancellationToken);
        if (page is null)
        {
            return NotFound();
        }

        var model = new LandingPageEditViewModel
        {
            Id = page.Id,
            Title = page.Title,
            Slug = page.Slug,
            HeroMediaAssetId = page.HeroMediaAssetId,
            CurrentHeroImageUrl = page.HeroImageUrl,
            Status = page.Status,
            StartDateUtc = page.StartDateUtc,
            EndDateUtc = page.EndDateUtc
        };

        return View(model);
    }

    [HttpPost("Edit/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        [FromForm] LandingPageEditViewModel model,
        CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await _landingPageService.SlugExistsAsync(model.Slug, id, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Slug), "Another landing page with this slug already exists.");
            return View(model);
        }

        var updated = await _landingPageService.UpdateAsync(new SaveLandingPageCommand
        {
            Id = id,
            Title = model.Title,
            Slug = model.Slug,
            HeroMediaAssetId = model.HeroMediaAssetId,
            Status = model.Status,
            StartDateUtc = model.StartDateUtc,
            EndDateUtc = model.EndDateUtc,
            ActorUserId = CurrentUserId
        }, cancellationToken);

        if (!updated)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Landing page updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!await _landingPageService.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Landing page deleted.";
        return RedirectToAction(nameof(Index));
    }
}
