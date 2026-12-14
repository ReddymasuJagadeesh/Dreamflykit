using Dreamflykit.Application.Media.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace Dreamflykit.Infrastructure.Media;

public sealed class MediaDeliveryService : IMediaDeliveryService
{
    private readonly IMediaStorageService _storage;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<MediaDeliveryService> _logger;

    public MediaDeliveryService(
        IMediaStorageService storage,
        IWebHostEnvironment environment,
        ILogger<MediaDeliveryService> logger)
    {
        _storage = storage;
        _environment = environment;
        _logger = logger;
    }

    public async Task<MediaDeliveryResult?> ResolveMediaAsync(string path, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Contains("..") || path.Contains(':'))
        {
            throw new ArgumentException("Invalid media path specification.", nameof(path));
        }

        var cleanPath = path.Trim().TrimStart('/', '\\');
        var objectKey = cleanPath.StartsWith("media/", StringComparison.OrdinalIgnoreCase)
            ? cleanPath
            : $"media/{cleanPath}";

        var cacheRoot = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "App_Data", "MediaCache"));
        var safeRelativePath = objectKey.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
        var cachedFilePath = Path.GetFullPath(Path.Combine(cacheRoot, safeRelativePath));

        if (!cachedFilePath.StartsWith(cacheRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Invalid media path boundary.", nameof(path));
        }

        var contentType = GetContentType(objectKey);

        if (File.Exists(cachedFilePath))
        {
            return new MediaDeliveryResult { PhysicalPath = cachedFilePath, ContentType = contentType };
        }

        string? fallbackKey = null;
        if (objectKey.Contains("_thumb.") || objectKey.Contains("_card.") || objectKey.Contains("_detail."))
        {
            fallbackKey = objectKey
                .Replace("_thumb.", ".")
                .Replace("_card.", ".")
                .Replace("_detail.", ".");
            var fallbackCachedFilePath = Path.Combine(cacheRoot, fallbackKey.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(fallbackCachedFilePath))
            {
                return new MediaDeliveryResult { PhysicalPath = fallbackCachedFilePath, ContentType = contentType };
            }
        }

        string? altKey = null;
        if (objectKey.StartsWith("media/products/", StringComparison.OrdinalIgnoreCase))
        {
            altKey = "media/product/" + objectKey["media/products/".Length..];
        }
        else if (objectKey.StartsWith("media/product/", StringComparison.OrdinalIgnoreCase))
        {
            altKey = "media/products/" + objectKey["media/product/".Length..];
        }
        else if (objectKey.StartsWith("media/categories/", StringComparison.OrdinalIgnoreCase))
        {
            altKey = "media/category/" + objectKey["media/categories/".Length..];
        }
        else if (objectKey.StartsWith("media/category/", StringComparison.OrdinalIgnoreCase))
        {
            altKey = "media/categories/" + objectKey["media/category/".Length..];
        }

        if (altKey != null)
        {
            var altCachedFilePath = Path.Combine(cacheRoot, altKey.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(altCachedFilePath))
            {
                return new MediaDeliveryResult { PhysicalPath = altCachedFilePath, ContentType = contentType };
            }
        }

        var s3Object = await _storage.GetObjectAsync(objectKey, cancellationToken);
        if (s3Object is null && fallbackKey != null)
        {
            s3Object = await _storage.GetObjectAsync(fallbackKey, cancellationToken);
        }
        if (s3Object is null && altKey != null)
        {
            s3Object = await _storage.GetObjectAsync(altKey, cancellationToken);
        }

        if (s3Object is null)
        {
            _logger.LogWarning("Media object not found in storage: {ObjectKey}", objectKey);
            return null;
        }

        await using (s3Object)
        {
            try
            {
                var directory = Path.GetDirectoryName(cachedFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var tempFile = Path.Combine(directory!, $"{Guid.NewGuid():N}.tmp");
                await using (var fileStream = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                {
                    await s3Object.Stream.CopyToAsync(fileStream, cancellationToken);
                }

                if (!File.Exists(cachedFilePath))
                {
                    File.Move(tempFile, cachedFilePath, overwrite: true);
                }
                else
                {
                    File.Delete(tempFile);
                }

                return new MediaDeliveryResult { PhysicalPath = cachedFilePath, ContentType = contentType };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to cache media object {ObjectKey}. Streaming directly.", objectKey);

                var memoryStream = new MemoryStream();
                await s3Object.Stream.CopyToAsync(memoryStream, cancellationToken);
                memoryStream.Position = 0;
                return new MediaDeliveryResult
                {
                    ContentStream = memoryStream,
                    ContentType = s3Object.ContentType ?? contentType
                };
            }
        }
    }

    private static string GetContentType(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext switch
        {
            ".webp" => "image/webp",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".svg" => "image/svg+xml",
            ".ico" => "image/x-icon",
            _ => "application/octet-stream"
        };
    }
}
