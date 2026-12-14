using Dreamflykit.Application.Identity.Interfaces;
using Dreamflykit.Application.Identity.Models;
using Dreamflykit.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Authorize(Roles = "SuperAdmin")]
[Route("Admin/[controller]")]
public sealed class SellersController : AdminBaseController
{
    private readonly IAdminSellerService _adminSellerService;

    public SellersController(IAdminSellerService adminSellerService)
    {
        _adminSellerService = adminSellerService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var sellers = await _adminSellerService.GetSellersAsync(search, cancellationToken);
        var list = sellers.Select(s => new AdminSellerListItemViewModel
        {
            SellerId = s.SellerId,
            FullName = s.FullName,
            Email = s.Email,
            PhoneNumber = s.PhoneNumber,
            IsActive = s.IsActive,
            IsLockedOut = s.IsLockedOut,
            TotalProducts = s.TotalProducts,
            PendingProducts = s.PendingProducts,
            ApprovedProducts = s.ApprovedProducts,
            AssignedCategoryNames = s.AssignedCategoryNames.ToList()
        }).ToList();

        var model = new AdminSellerListViewModel
        {
            Sellers = list,
            SearchTerm = search,
            TotalCount = list.Count
        };

        return View(model);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        ViewBag.Categories = await _adminSellerService.GetActiveCategoriesAsync(cancellationToken);
        return View(new AdminCreateSellerViewModel());
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminCreateSellerViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _adminSellerService.GetActiveCategoriesAsync(cancellationToken);
            return View(model);
        }

        var result = await _adminSellerService.CreateSellerAsync(
            new CreateSellerCommand
            {
                FirstName = model.FirstName,
                LastName = model.LastName,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                Password = model.Password,
                IsActive = model.IsActive,
                SelectedCategoryIds = model.SelectedCategoryIds ?? new List<Guid>()
            },
            cancellationToken);

        if (!result.Succeeded)
        {
            ViewBag.Categories = await _adminSellerService.GetActiveCategoriesAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(result.ErrorField) && !string.IsNullOrWhiteSpace(result.Message))
            {
                ModelState.AddModelError(result.ErrorField, result.Message);
            }
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var seller = await _adminSellerService.GetSellerForEditAsync(id, cancellationToken);
        if (seller is null)
        {
            return NotFound();
        }

        ViewBag.Categories = await _adminSellerService.GetActiveCategoriesAsync(cancellationToken);

        var model = new AdminEditSellerViewModel
        {
            SellerId = seller.SellerId,
            FirstName = seller.FirstName,
            LastName = seller.LastName,
            Email = seller.Email,
            PhoneNumber = seller.PhoneNumber,
            IsActive = seller.IsActive,
            SelectedCategoryIds = seller.SelectedCategoryIds
        };

        return View(model);
    }

    [HttpPost("Edit/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, AdminEditSellerViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.SellerId)
        {
            return BadRequest();
        }

        var existing = await _adminSellerService.GetSellerForEditAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _adminSellerService.GetActiveCategoriesAsync(cancellationToken);
            return View(model);
        }

        var result = await _adminSellerService.UpdateSellerAsync(
            new UpdateSellerCommand
            {
                SellerId = id,
                FirstName = model.FirstName,
                LastName = model.LastName,
                PhoneNumber = model.PhoneNumber,
                IsActive = model.IsActive,
                SelectedCategoryIds = model.SelectedCategoryIds ?? new List<Guid>()
            },
            cancellationToken);

        if (!result.Found)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("ToggleLock")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock([FromForm] Guid sellerId, CancellationToken cancellationToken)
    {
        var result = await _adminSellerService.ToggleSellerLockAsync(sellerId, cancellationToken);
        if (!result.Found)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
