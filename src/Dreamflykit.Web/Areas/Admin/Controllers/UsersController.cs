using Dreamflykit.Application.Identity.Interfaces;
using Dreamflykit.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Authorize(Roles = "SuperAdmin")]
[Route("Admin/[controller]")]
public sealed class UsersController : AdminBaseController
{
    private readonly IAdminUserService _adminUserService;

    public UsersController(IAdminUserService adminUserService)
    {
        _adminUserService = adminUserService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var users = await _adminUserService.GetUsersAsync(search, cancellationToken);
        var list = users.Select(u => new AdminUserListItemViewModel
        {
            UserId = u.UserId,
            Email = u.Email,
            FullName = u.FullName,
            PhoneNumber = u.PhoneNumber,
            Roles = u.Roles.ToList(),
            IsLockedOut = u.IsLockedOut,
            IsActive = u.IsActive,
            LockoutEnd = u.LockoutEnd
        }).ToList();

        return View(list);
    }

    [HttpPost("AssignRole")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRole(
        [FromForm] Guid userId,
        [FromForm] string roleName,
        [FromForm] bool assign,
        CancellationToken cancellationToken)
    {
        var result = await _adminUserService.AssignRoleAsync(userId, roleName, assign, cancellationToken);
        if (!result.Found)
        {
            return NotFound();
        }

        if (!result.Succeeded && !string.IsNullOrWhiteSpace(result.Message))
        {
            TempData["ErrorMessage"] = result.Message;
        }
        else if (result.Succeeded && !string.IsNullOrWhiteSpace(result.Message))
        {
            TempData["SuccessMessage"] = result.Message;
        }

        return RedirectToAction("Index");
    }

    [HttpPost("ToggleLock")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock([FromForm] Guid userId, CancellationToken cancellationToken)
    {
        var result = await _adminUserService.ToggleLockAsync(userId, cancellationToken);
        if (!result.Found)
        {
            return NotFound();
        }

        if (!result.Succeeded && !string.IsNullOrWhiteSpace(result.Message))
        {
            TempData["ErrorMessage"] = result.Message;
        }
        else if (result.Succeeded && !string.IsNullOrWhiteSpace(result.Message))
        {
            TempData["SuccessMessage"] = result.Message;
        }

        return RedirectToAction("Index");
    }
}
