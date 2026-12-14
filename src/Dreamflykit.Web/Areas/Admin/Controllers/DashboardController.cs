using Dreamflykit.Application.Admin.Interfaces;
using Dreamflykit.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Route("Admin")]
[Route("Admin/[controller]")]
public sealed class DashboardController : AdminBaseController
{
    private readonly IAdminDashboardService _dashboardService;

    public DashboardController(IAdminDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var summary = await _dashboardService.GetSummaryAsync(cancellationToken);

        var model = new AdminDashboardViewModel
        {
            TotalOrders = summary.TotalOrders,
            TotalRevenue = summary.TotalRevenue,
            TotalProducts = summary.TotalProducts,
            TotalCustomers = summary.TotalCustomers,
            PendingOrders = summary.PendingOrders,
            DeliveredOrders = summary.DeliveredOrders,
            PendingSellerApprovals = summary.PendingSellerApprovals,
            TotalSellers = summary.TotalSellers,
            RecentOrders = summary.RecentOrders.Select(r => new AdminOrderListItemViewModel
            {
                OrderId = r.OrderId,
                OrderNumber = r.OrderNumber,
                CustomerName = r.CustomerName,
                CustomerEmail = r.CustomerEmail,
                ItemCount = r.ItemCount,
                TotalAmount = r.TotalAmount,
                Status = r.Status,
                CreatedAtUtc = r.CreatedAtUtc
            }).ToList(),
            IsSuperAdmin = User.IsInRole("SuperAdmin")
        };

        return View(model);
    }
}
