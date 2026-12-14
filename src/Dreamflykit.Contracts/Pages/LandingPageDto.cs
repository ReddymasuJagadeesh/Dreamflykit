namespace Dreamflykit.Contracts.Pages;

public sealed class LandingPageDto
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string? HeroImageUrl { get; init; }
    public bool IsActive { get; init; }
}
