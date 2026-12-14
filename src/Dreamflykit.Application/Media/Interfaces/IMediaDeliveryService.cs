namespace Dreamflykit.Application.Media.Interfaces;

public sealed class MediaDeliveryResult : IAsyncDisposable
{
    public string? PhysicalPath { get; init; }
    public Stream? ContentStream { get; init; }
    public string ContentType { get; init; } = "application/octet-stream";
    public bool IsPhysicalFile => !string.IsNullOrWhiteSpace(PhysicalPath);

    public async ValueTask DisposeAsync()
    {
        if (ContentStream != null)
        {
            await ContentStream.DisposeAsync();
        }
    }
}

public interface IMediaDeliveryService
{
    Task<MediaDeliveryResult?> ResolveMediaAsync(string path, CancellationToken cancellationToken = default);
}
