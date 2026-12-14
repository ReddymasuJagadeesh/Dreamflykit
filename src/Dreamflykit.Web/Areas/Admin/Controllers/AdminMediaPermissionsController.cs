using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Domain.Media;
using Dreamflykit.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Authorize(Roles = "SuperAdmin")]
[Route("Admin/MediaPermissions")]
public sealed class AdminMediaPermissionsController : AdminBaseController
{
    private readonly IMediaPermissionService _permissionService;

    public AdminMediaPermissionsController(IMediaPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var entries = await _permissionService.GetPermissionMatrixAsync(cancellationToken);
        var userSummaries = entries.Select(e => new UserPermissionSummaryDto
        {
            UserId = e.UserId,
            Email = e.Email,
            Role = e.Role,
            GrantedPermissions = e.GrantedPermissions
        }).ToList();

        var model = new MediaPermissionMatrixViewModel
        {
            Users = userSummaries,
            MediaTypes = Enum.GetValues<MediaType>(),
            PermissionTypes = Enum.GetValues<MediaPermissionType>()
        };

        return View("~/Areas/Admin/Views/MediaPermissions/Index.cshtml", model);
    }

    [HttpPost("Toggle")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(
        [FromForm] UpdateUserPermissionRequest request,
        CancellationToken cancellationToken)
    {
        var currentUserIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        _ = Guid.TryParse(currentUserIdClaim, out var grantedBy);

        await _permissionService.GrantOrRevokeAsync(
            request.UserId,
            request.MediaType,
            request.PermissionType,
            request.IsGranted,
            grantedBy,
            cancellationToken);

        return Json(new { success = true });
    }
}
