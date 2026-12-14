using Dreamflykit.Domain.Catalog;
using Dreamflykit.Domain.Common;

namespace Dreamflykit.Domain.Tests;

public sealed class ProductReviewDomainTests
{
    [Fact]
    public void ProductReview_WithValidInputs_InstantiatesCorrectly()
    {
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var review = new ProductReview(
            productId: productId,
            userId: userId,
            customerName: "Siddharth Verma",
            rating: 5,
            title: "Superb kit essentials",
            comment: "Loved the quality and packaging.",
            isVerifiedPurchase: true);

        Assert.Equal(productId, review.ProductId);
        Assert.Equal(userId, review.UserId);
        Assert.Equal("Siddharth Verma", review.CustomerName);
        Assert.Equal(5, review.Rating);
        Assert.Equal("Superb kit essentials", review.Title);
        Assert.Equal("Loved the quality and packaging.", review.Comment);
        Assert.True(review.IsVerifiedPurchase);
        Assert.True(review.IsApproved);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void ProductReview_WithInvalidRating_ThrowsDomainException(int invalidRating)
    {
        var ex = Assert.Throws<DomainException>(() =>
            new ProductReview(
                productId: Guid.NewGuid(),
                userId: Guid.NewGuid(),
                customerName: "Aarav",
                rating: invalidRating,
                title: "Nice",
                comment: "Good"));

        Assert.Contains("Rating must be between 1 and 5", ex.Message);
    }

    [Fact]
    public void ProductReview_WithEmptyTitle_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() =>
            new ProductReview(
                productId: Guid.NewGuid(),
                userId: Guid.NewGuid(),
                customerName: "Aarav",
                rating: 4,
                title: "   ",
                comment: "Good"));

        Assert.Contains("Review title is required", ex.Message);
    }
}
