using Dreamflykit.Application.Catalog.Models;
using Dreamflykit.Application.Inventory.Interfaces;
using Dreamflykit.Application.Inventory.Services;
using Dreamflykit.Domain.Common;
using Dreamflykit.Domain.Inventory;
using Moq;

namespace Dreamflykit.Application.Tests;

public sealed class InventoryAndCatalogApplicationTests
{
    [Fact]
    public void ProductRatingSummaryDto_CalculatesPercentagesAndAverages()
    {
        var summary = new ProductRatingSummaryDto
        {
            AverageRating = 4.5m,
            TotalReviews = 100,
            FiveStarCount = 60,
            FourStarCount = 30,
            ThreeStarCount = 10,
            TwoStarCount = 0,
            OneStarCount = 0
        };

        Assert.Equal(60, summary.GetPercentage(summary.FiveStarCount));
        Assert.Equal(30, summary.GetPercentage(summary.FourStarCount));
        Assert.Equal(10, summary.GetPercentage(summary.ThreeStarCount));
        Assert.Equal(0, summary.GetPercentage(summary.TwoStarCount));
        Assert.Equal(4.5m, summary.AverageRating);
    }

    [Fact]
    public async Task InventoryService_ReserveStockAsync_ThrowsWhenItemNotProvisioned()
    {
        var invRepoMock = new Mock<IInventoryRepository>();
        invRepoMock.Setup(r => r.GetByVariantIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<InventoryItem>());

        var warehouse = new Warehouse("Main Warehouse", "BLR-01", "123 Indiranagar", "Bengaluru", "Karnataka", "560038", "India");
        invRepoMock.Setup(r => r.GetOrCreateDefaultWarehouseAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(warehouse);

        var service = new InventoryService(invRepoMock.Object);
        var variantId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            service.ReserveStockAsync(new[] { (variantId, 1) }, "DFK-TEST-001", CancellationToken.None));

        Assert.Contains("Inventory record not found", ex.Message);
        Assert.Contains("unprovisioned", ex.Message);
    }
}
