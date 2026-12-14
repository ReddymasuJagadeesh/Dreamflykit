namespace Dreamflykit.Contracts.Catalog;

public sealed class SubmitProductReviewRequest
{
    public Guid ProductId { get; init; }
    public int Rating { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Comment { get; init; } = string.Empty;
}
