using Dreamflykit.Domain.Common;
using Dreamflykit.Domain.Inventory;
using Dreamflykit.Domain.Orders;

namespace Dreamflykit.Domain.Tests;

public sealed class InventoryAndOrderDomainTests
{
    [Fact]
    public void InventoryItem_ReserveStock_SucceedsWhenStockSufficient()
    {
        var item = new InventoryItem(Guid.NewGuid(), Guid.NewGuid(), availableQuantity: 10, reservedQuantity: 0);

        item.ReserveStock(3);

        Assert.Equal(7, item.AvailableQuantity);
        Assert.Equal(3, item.ReservedQuantity);
        Assert.Equal(10, item.TotalQuantity);
        Assert.Equal(7, item.SellableQuantity);
    }

    [Fact]
    public void InventoryItem_ReserveStock_ThrowsWhenStockInsufficient()
    {
        var item = new InventoryItem(Guid.NewGuid(), Guid.NewGuid(), availableQuantity: 2, reservedQuantity: 0);

        Assert.Throws<DomainException>(() => item.ReserveStock(5));
    }

    [Fact]
    public void InventoryItem_ReleaseReservation_RestoresAvailableQuantity()
    {
        var item = new InventoryItem(Guid.NewGuid(), Guid.NewGuid(), availableQuantity: 5, reservedQuantity: 5);

        item.ReleaseReservation(2);

        Assert.Equal(7, item.AvailableQuantity);
        Assert.Equal(3, item.ReservedQuantity);
    }

    [Fact]
    public void Order_RecordPaymentSuccess_IsIdempotent()
    {
        var addr = new OrderAddress("John Doe", "9999999999", "123 Main St", null, "Bengaluru", "Karnataka", "560001", "India");
        var item = new OrderItem(Guid.NewGuid(), "Sample Product", "Standard", "SKU123", null, 1000m, 1200m, 1);
        var order = new Order(Guid.NewGuid(), "DFK-TEST-1234", addr, addr, new[] { item });

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.PaymentId);

        order.RecordPaymentSuccess("PAY_12345");

        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Equal("PAY_12345", order.PaymentId);

        var exception = Record.Exception(() => order.RecordPaymentSuccess("PAY_12345"));

        Assert.Null(exception);
        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Equal("PAY_12345", order.PaymentId);
    }
}
