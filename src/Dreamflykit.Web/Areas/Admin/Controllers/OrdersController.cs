using Dreamflykit.Application.Admin.Interfaces;
using Dreamflykit.Domain.Orders;
using Dreamflykit.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Route("Admin/[controller]")]
public sealed class OrdersController : AdminBaseController
{
    private readonly IAdminOrderService _orderService;

    public OrdersController(IAdminOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] OrderStatus? status,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var (orders, totalCount) = await _orderService.GetOrdersAsync(status, search, cancellationToken);

        var items = orders.Select(o => new AdminOrderListItemViewModel
        {
            OrderId = o.OrderId,
            OrderNumber = o.OrderNumber,
            CustomerName = o.CustomerName,
            CustomerEmail = o.CustomerEmail,
            ItemCount = o.ItemCount,
            TotalAmount = o.TotalAmount,
            Status = o.Status,
            CreatedAtUtc = o.CreatedAtUtc
        }).ToList();

        var model = new AdminOrderListViewModel
        {
            Orders = items,
            SelectedStatus = status,
            SearchTerm = search,
            TotalCount = totalCount
        };

        return View(model);
    }

    [HttpGet("Details/{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var details = await _orderService.GetOrderDetailsAsync(id, cancellationToken);
        if (details is null)
        {
            return NotFound();
        }

        var model = new AdminOrderDetailsViewModel
        {
            OrderId = details.OrderId,
            OrderNumber = details.OrderNumber,
            CustomerName = details.CustomerName,
            CustomerEmail = details.CustomerEmail,
            CustomerPhone = details.CustomerPhone,
            Status = details.Status,
            PaymentMethod = "COD / Online",
            TrackingNumber = details.OrderNumber,
            TotalAmount = details.TotalAmount,
            Subtotal = details.Subtotal,
            ShippingFee = details.ShippingFee,
            CreatedAtUtc = details.CreatedAtUtc,
            ShippedAtUtc = details.ShippedAtUtc,
            DeliveredAtUtc = details.DeliveredAtUtc,
            ShippingFullName = details.ShippingFullName,
            ShippingPhone = details.ShippingPhone,
            ShippingAddressLine = details.ShippingAddressLine,
            ShippingCity = details.ShippingCity,
            ShippingState = details.ShippingState,
            ShippingPostalCode = details.ShippingPostalCode,
            ShippingCountry = details.ShippingCountry,
            CancellationReason = details.CancellationReason,
            PaymentOrderId = details.PaymentOrderId,
            Items = details.Items.Select(i => new AdminOrderItemViewModel
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                VariantName = i.VariantName,
                Sku = i.Sku,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity,
                ImageUrl = i.ImageUrl
            }).ToList(),
            AvailableNextStatuses = GetNextAllowedStatuses(details.Status)
        };

        return View(model);
    }

    [HttpPost("UpdateStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        [FromForm] Guid orderId,
        [FromForm] OrderStatus newStatus,
        [FromForm] string? cancellationReason,
        CancellationToken cancellationToken)
    {
        var result = await _orderService.UpdateOrderStatusAsync(orderId, newStatus, cancellationReason, cancellationToken);
        if (!result.Found)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
        }

        return RedirectToAction("Details", new { id = orderId });
    }

    private static IReadOnlyList<OrderStatus> GetNextAllowedStatuses(OrderStatus current)
    {
        return current switch
        {
            OrderStatus.Pending => [OrderStatus.Confirmed, OrderStatus.Cancelled],
            OrderStatus.Confirmed => [OrderStatus.Processing, OrderStatus.Cancelled],
            OrderStatus.Processing => [OrderStatus.Packed, OrderStatus.Cancelled],
            OrderStatus.Packed => [OrderStatus.Shipped],
            OrderStatus.Shipped => [OrderStatus.OutForDelivery],
            OrderStatus.OutForDelivery => [OrderStatus.Delivered],
            OrderStatus.ReturnRequested => [OrderStatus.ReturnApproved],
            OrderStatus.ReturnApproved => [OrderStatus.Refunded],
            _ => []
        };
    }
}
