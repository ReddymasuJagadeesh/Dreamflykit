using Dreamflykit.Application.Admin.Interfaces;
using Dreamflykit.Application.Admin.Models;
using Dreamflykit.Application.Inventory.Interfaces;
using Dreamflykit.Domain.Common;
using Dreamflykit.Domain.Orders;
using Dreamflykit.Infrastructure.Identity;
using Dreamflykit.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dreamflykit.Infrastructure.Admin;

public sealed class AdminOrderService : IAdminOrderService
{
    private readonly DreamflykitDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IInventoryService _inventoryService;

    public AdminOrderService(
        DreamflykitDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IInventoryService inventoryService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _inventoryService = inventoryService;
    }

    public async Task<(IReadOnlyList<AdminOrderSummaryDto> Orders, int TotalCount)> GetOrdersAsync(
        OrderStatus? status,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Orders.AsNoTracking().AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(o => o.OrderNumber.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var ordersRaw = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(50)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                o.UserId,
                TotalAmount = o.Items.Sum(i => i.UnitPrice * i.Quantity),
                o.Status,
                o.CreatedAtUtc,
                ItemCount = o.Items.Count
            })
            .ToListAsync(cancellationToken);

        var userIds = ordersRaw.Select(r => r.UserId).Distinct().ToList();
        var users = await _userManager.Users
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new { Name = $"{u.FirstName} {u.LastName}".Trim(), u.Email }, cancellationToken);

        var items = ordersRaw.Select(o =>
        {
            users.TryGetValue(o.UserId, out var usr);
            return new AdminOrderSummaryDto
            {
                OrderId = o.Id,
                OrderNumber = o.OrderNumber,
                CustomerName = string.IsNullOrWhiteSpace(usr?.Name) ? "Customer" : usr.Name,
                CustomerEmail = usr?.Email ?? "N/A",
                ItemCount = o.ItemCount,
                TotalAmount = o.TotalAmount,
                Status = o.Status,
                CreatedAtUtc = o.CreatedAtUtc
            };
        }).ToList();

        return (items, totalCount);
    }

    public async Task<AdminOrderDetailsDto?> GetOrderDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null) return null;

        var customer = await _userManager.FindByIdAsync(order.UserId.ToString());

        var items = order.Items.Select(i => new AdminOrderLineDto
        {
            ProductId = i.ProductVariantId,
            ProductName = i.ProductName,
            VariantName = i.VariantName,
            Sku = i.Sku,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity,
            ImageUrl = i.ImageUrl
        }).ToList();

        return new AdminOrderDetailsDto
        {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            CustomerName = customer != null ? $"{customer.FirstName} {customer.LastName}".Trim() : "Customer",
            CustomerEmail = customer?.Email ?? "N/A",
            CustomerPhone = customer?.PhoneNumber ?? order.ShippingAddress.Phone,
            Status = order.Status,
            TotalAmount = order.GrandTotal,
            Subtotal = order.Subtotal,
            ShippingFee = order.DeliveryCharge,
            CreatedAtUtc = order.CreatedAtUtc,
            ShippedAtUtc = order.ShippedAtUtc,
            DeliveredAtUtc = order.DeliveredAtUtc,
            ShippingFullName = order.ShippingAddress.FullName,
            ShippingPhone = order.ShippingAddress.Phone,
            ShippingAddressLine = $"{order.ShippingAddress.AddressLine1} {order.ShippingAddress.AddressLine2}".Trim(),
            ShippingCity = order.ShippingAddress.City,
            ShippingState = order.ShippingAddress.State,
            ShippingPostalCode = order.ShippingAddress.PostalCode,
            ShippingCountry = order.ShippingAddress.Country,
            CancellationReason = order.CancellationReason,
            PaymentOrderId = order.PaymentOrderId,
            Items = items
        };
    }

    public async Task<AdminOrderUpdateResult> UpdateOrderStatusAsync(
        Guid orderId,
        OrderStatus newStatus,
        string? cancellationReason,
        CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return new AdminOrderUpdateResult { Found = false, Succeeded = false };
        }

        try
        {
            switch (newStatus)
            {
                case OrderStatus.Confirmed:
                    order.Confirm();
                    break;
                case OrderStatus.Processing:
                    order.StartProcessing();
                    break;
                case OrderStatus.Packed:
                    order.Pack();
                    break;
                case OrderStatus.Shipped:
                    order.Ship();
                    break;
                case OrderStatus.OutForDelivery:
                    order.MarkOutForDelivery();
                    break;
                case OrderStatus.Delivered:
                    order.MarkDelivered();
                    break;
                case OrderStatus.Cancelled:
                    order.Cancel(string.IsNullOrWhiteSpace(cancellationReason) ? "Cancelled by Admin" : cancellationReason);
                    var itemsToRelease = order.Items.Select(i => (i.ProductVariantId, i.Quantity)).ToList();
                    await _inventoryService.ReleaseReservedStockAsync(
                        itemsToRelease,
                        order.OrderNumber,
                        string.IsNullOrWhiteSpace(cancellationReason) ? "Cancelled by Admin" : cancellationReason,
                        cancellationToken);
                    break;
                case OrderStatus.ReturnApproved:
                    order.ApproveReturn();
                    break;
                case OrderStatus.Refunded:
                    order.MarkRefunded();
                    var itemsToRestock = order.Items.Select(i => (i.ProductVariantId, i.Quantity)).ToList();
                    await _inventoryService.RestockReturnedItemsAsync(
                        itemsToRestock,
                        order.OrderNumber,
                        order.CancellationReason ?? "Customer Return Refund Processed",
                        cancellationToken);
                    break;
                default:
                    return new AdminOrderUpdateResult
                    {
                        Found = true,
                        Succeeded = false,
                        Message = $"Direct transition to {newStatus} is not supported."
                    };
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return new AdminOrderUpdateResult
            {
                Found = true,
                Succeeded = true,
                Message = $"Order {order.OrderNumber} status successfully updated to {newStatus}."
            };
        }
        catch (DomainException ex)
        {
            return new AdminOrderUpdateResult
            {
                Found = true,
                Succeeded = false,
                Message = ex.Message
            };
        }
    }
}
