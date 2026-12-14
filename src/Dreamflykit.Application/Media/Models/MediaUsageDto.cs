namespace Dreamflykit.Application.Media.Models;

public sealed class MediaUsageDto
{
    public string ResourceType { get; init; } = string.Empty;
    public string ResourceTitle { get; init; } = string.Empty;
    public string? ResourceUrl { get; init; }
}
