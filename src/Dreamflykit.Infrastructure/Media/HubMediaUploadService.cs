using Dreamflykit.Application.Media.Interfaces;
using Microsoft.AspNetCore.Hosting;

namespace Dreamflykit.Infrastructure.Media;

public sealed class HubMediaUploadService : IHubMediaUploadService
{
    private readonly IWebHostEnvironment _env;

    public HubMediaUploadService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task<string> SaveLocalAssetAsync(
        string[] webSubFolderSegments,
        string filePrefix,
        string fileExtension,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(webSubFolderSegments);
        ArgumentNullException.ThrowIfNull(content);

        if (webSubFolderSegments.Length == 0 || webSubFolderSegments.Any(s => string.IsNullOrWhiteSpace(s) || s.Contains("..") || s.Contains('/') || s.Contains('\\')))
        {
            throw new ArgumentException("Invalid upload folder path.", nameof(webSubFolderSegments));
        }

        var webRoot = !string.IsNullOrWhiteSpace(_env.WebRootPath)
            ? _env.WebRootPath
            : Path.Combine(AppContext.BaseDirectory, "wwwroot");

        var webRootFull = Path.GetFullPath(webRoot);
        var uploadDir = Path.GetFullPath(Path.Combine(new[] { webRootFull }.Concat(webSubFolderSegments).ToArray()));

        if (!uploadDir.StartsWith(webRootFull, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Upload path outside web root boundary.");
        }

        if (!Directory.Exists(uploadDir))
        {
            Directory.CreateDirectory(uploadDir);
        }

        var cleanExt = fileExtension.StartsWith('.') ? fileExtension.ToLowerInvariant() : "." + fileExtension.ToLowerInvariant();
        var fileName = $"{filePrefix}{DateTime.UtcNow:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}{cleanExt}";
        var fullPath = Path.Combine(uploadDir, fileName);

        await using var outStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        if (content.CanSeek)
        {
            content.Position = 0;
        }
        await content.CopyToAsync(outStream, cancellationToken);

        return "/" + string.Join("/", webSubFolderSegments) + "/" + fileName;
    }
}
