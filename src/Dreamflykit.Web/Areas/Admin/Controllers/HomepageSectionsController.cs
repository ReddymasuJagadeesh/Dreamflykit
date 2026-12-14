using Dreamflykit.Application.Content.Interfaces;
using Dreamflykit.Application.Content.Models;
using Dreamflykit.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Route("Admin/[controller]")]
public sealed class HomepageSectionsController : AdminBaseController
{
    private readonly IHomepageSectionAdminService _sectionService;

    public HomepageSectionsController(IHomepageSectionAdminService sectionService)
    {
        _sectionService = sectionService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var sections = await _sectionService.GetAllAsync(cancellationToken);

        var dtoList = sections.Select(s => new HomepageSectionItemDto
        {
            Id = s.Id,
            SectionKey = s.SectionKey,
            MediaAssetId = s.MediaAssetId,
            ImageUrl = s.ImageUrl,
            Title = s.Title,
            Subtitle = s.Subtitle,
            DisplayOrder = s.DisplayOrder,
            IsActive = s.IsActive,
            IsPublished = s.IsPublished
        }).ToList();

        return View(new HomepageSectionListViewModel { Sections = dtoList });
    }

    [HttpGet("Edit/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var section = await _sectionService.GetByIdAsync(id, cancellationToken);
        if (section is null)
        {
            return NotFound();
        }

        var model = new HomepageSectionEditViewModel
        {
            Id = section.Id,
            SectionKey = section.SectionKey,
            MediaAssetId = section.MediaAssetId,
            CurrentImageUrl = section.ImageUrl,
            Title = section.Title,
            Subtitle = section.Subtitle,
            DisplayOrder = section.DisplayOrder,
            IsActive = section.IsActive,
            IsPublished = section.IsPublished
        };

        return View(model);
    }

    [HttpPost("Edit/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        [FromForm] HomepageSectionEditViewModel model,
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

        var updated = await _sectionService.UpdateAsync(new SaveHomepageSectionCommand
        {
            Id = id,
            Title = model.Title,
            Subtitle = model.Subtitle,
            DisplayOrder = model.DisplayOrder,
            MediaAssetId = model.MediaAssetId,
            IsActive = model.IsActive,
            IsPublished = model.IsPublished,
            ActorUserId = CurrentUserId
        }, cancellationToken);

        if (!updated)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Homepage section updated successfully.";
        return RedirectToAction(nameof(Index));
    }
}
