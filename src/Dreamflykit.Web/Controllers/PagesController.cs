using Dreamflykit.Application.Content.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Controllers;

[Route("pages")]
public sealed class PagesController : Controller
{
    private readonly ILandingPageService _landingPageService;

    public PagesController(ILandingPageService landingPageService)
    {
        _landingPageService = landingPageService;
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Detail(string slug, CancellationToken cancellationToken)
    {
        var page = await _landingPageService.GetPublishedBySlugAsync(slug, cancellationToken);
        if (page is null)
        {
            return NotFound();
        }

        ViewData["Title"] = page.Title;
        ViewData["HeroImageUrl"] = page.HeroImageUrl;

        return View(page);
    }
}
