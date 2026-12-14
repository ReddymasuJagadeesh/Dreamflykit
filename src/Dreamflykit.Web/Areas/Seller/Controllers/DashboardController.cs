using Dreamflykit.Application.Seller.Interfaces;
using Dreamflykit.Web.Areas.Seller.Models;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Seller.Controllers;

[Route("Seller")]
[Route("Seller/[controller]")]
public sealed class DashboardController : SellerBaseController
{
    private readonly ISellerPortalService _sellerPortalService;

    public DashboardController(ISellerPortalService sellerPortalService)
    {
        _sellerPortalService = sellerPortalService;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var dto = await _sellerPortalService.GetDashboardAsync(CurrentUserId, cancellationToken);

        var model = new SellerDashboardViewModel
        {
            SellerName = dto.SellerName,
            SellerEmail = dto.SellerEmail,
            TotalProducts = dto.TotalProducts,
            PendingCount = dto.PendingCount,
            ApprovedCount = dto.ApprovedCount,
            RejectedCount = dto.RejectedCount,
            PromotedCount = dto.PromotedCount,
            RecentProducts = dto.RecentProducts.Select(p => new SellerProductListItemViewModel
            {
                ProductId = p.ProductId,
                Name = p.Name,
                Slug = p.Slug,
                CategoryName = p.CategoryName,
                SellingPrice = p.SellingPrice,
                Mrp = p.Mrp,
                ImageUrl = p.ImageUrl ?? "/images/products/product-placeholder.webp",
                IsActive = p.IsActive,
                IsPromoted = p.IsPromoted,
                ApprovalStatus = p.ApprovalStatus,
                RejectionReason = p.RejectionReason,
                CreatedAtUtc = p.CreatedAtUtc
            }).ToList()
        };

        return View(model);
    }
}
