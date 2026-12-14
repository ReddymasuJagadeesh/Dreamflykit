using Dreamflykit.Application.Media.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Controllers;

/// <summary>
/// High-performance media delivery controller that securely serves and caches
/// assets stored in private AWS S3 buckets to guest visitors, logged-in customers,
/// and admin preview portals without exposing raw S3 credentials or returning 403 Forbidden.
/// </summary>
[AllowAnonymous]
public sealed class MediaDeliveryController : Controller
{
    private readonly IMediaDeliveryService _deliveryService;

    public MediaDeliveryController(IMediaDeliveryService deliveryService)
    {
        _deliveryService = deliveryService;
    }

    [HttpGet("media/{*path}")]
    [ResponseCache(Duration = 2592000, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetMedia(string? path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return BadRequest("Invalid media path specification.");
        }

        try
        {
            var result = await _deliveryService.ResolveMediaAsync(path, cancellationToken);
            if (result is null)
            {
                return NotFound();
            }

            Response.Headers.CacheControl = "public, max-age=2592000, immutable";

            if (result.IsPhysicalFile && !string.IsNullOrEmpty(result.PhysicalPath))
            {
                await result.DisposeAsync();
                return PhysicalFile(result.PhysicalPath, result.ContentType);
            }

            if (result.ContentStream != null)
            {
                return File(result.ContentStream, result.ContentType);
            }

            await result.DisposeAsync();
            return NotFound();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
