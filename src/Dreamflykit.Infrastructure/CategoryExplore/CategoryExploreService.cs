using System.Text.Json;
using Dreamflykit.Application.Caching.Interfaces;
using Dreamflykit.Application.CategoryExplore.Interfaces;
using Dreamflykit.Application.CategoryExplore.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Dreamflykit.Infrastructure.CategoryExplore;

public sealed class CategoryExploreService : ICategoryExploreService
{
    private readonly IMemoryCache _cache;
    private readonly ICacheService? _cacheService;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<CategoryExploreService> _logger;

    private static readonly SemaphoreSlim Semaphore = new(1, 1);
    private const string CacheKey = "Dreamflykit_CategoryExploreRegistry";
    private readonly string _filePath;

    public CategoryExploreService(
        IMemoryCache cache,
        IWebHostEnvironment env,
        ILogger<CategoryExploreService> logger,
        ICacheService? cacheService = null)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _env = env ?? throw new ArgumentNullException(nameof(env));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _cacheService = cacheService;

        var contentRoot = !string.IsNullOrWhiteSpace(_env.WebRootPath)
            ? _env.WebRootPath
            : Path.Combine(_env.ContentRootPath, "wwwroot");

        var dataDir = Path.Combine(contentRoot, "data");
        if (!Directory.Exists(dataDir))
        {
            Directory.CreateDirectory(dataDir);
        }

        _filePath = Path.Combine(dataDir, "category_explore_registry.json");
    }

    public async Task<CategoryExploreRegistryDto> GetAllHubsAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue(CacheKey, out CategoryExploreRegistryDto? cached) && cached != null)
        {
            return cached;
        }

        if (_cacheService != null)
        {
            var dist = await _cacheService.GetAsync<CategoryExploreRegistryDto>(CacheKey, ct);
            if (dist != null)
            {
                _cache.Set(CacheKey, dist, TimeSpan.FromMinutes(30));
                return dist;
            }
        }

        await Semaphore.WaitAsync(ct);
        try
        {
            var data = await LoadRegistryInternalAsync(ct);
            _cache.Set(CacheKey, data, TimeSpan.FromMinutes(30));
            return data;
        }
        finally
        {
            Semaphore.Release();
        }
    }

    public async Task<CategoryExploreHubDto?> GetHubAsync(string hubSlug, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(hubSlug)) return null;
        var registry = await GetAllHubsAsync(ct);
        return registry.GetHub(hubSlug);
    }

    public async Task<bool> SaveHubAsync(CategoryExploreHubDto hub, CancellationToken ct = default)
    {
        if (hub == null || string.IsNullOrWhiteSpace(hub.HubSlug)) return false;

        await Semaphore.WaitAsync(ct);
        try
        {
            var registry = await LoadRegistryInternalAsync(ct);
            registry.Hubs[hub.HubSlug.Trim().ToLowerInvariant()] = hub;

            var success = await SaveToFileAsync(registry, ct);
            if (success)
            {
                _cache.Set(CacheKey, registry, TimeSpan.FromMinutes(30));
                if (_cacheService != null)
                {
                    await _cacheService.SetAsync(CacheKey, registry, TimeSpan.FromHours(2), ct);
                }
                _logger.LogInformation("Saved Category Explore config for hub {Slug}", hub.HubSlug);
            }
            return success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save Category Explore config for hub {Slug}", hub.HubSlug);
            return false;
        }
        finally
        {
            Semaphore.Release();
        }
    }

    public async Task<bool> ResetHubDefaultsAsync(string? hubSlug = null, CancellationToken ct = default)
    {
        await Semaphore.WaitAsync(ct);
        try
        {
            var defaults = CategoryExploreRegistryDto.CreateDefaultRegistry();
            CategoryExploreRegistryDto target;

            if (string.IsNullOrWhiteSpace(hubSlug))
            {
                target = defaults;
            }
            else
            {
                target = await LoadRegistryInternalAsync(ct);
                var defaultHub = defaults.GetHub(hubSlug);
                if (defaultHub != null)
                {
                    target.Hubs[defaultHub.HubSlug.Trim().ToLowerInvariant()] = defaultHub;
                }
            }

            var success = await SaveToFileAsync(target, ct);
            if (success)
            {
                _cache.Set(CacheKey, target, TimeSpan.FromMinutes(30));
                if (_cacheService != null)
                {
                    await _cacheService.SetAsync(CacheKey, target, TimeSpan.FromHours(2), ct);
                }
                _logger.LogInformation("Reset Category Explore defaults for {HubSlug}", hubSlug ?? "ALL");
            }
            return success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reset Category Explore defaults for {HubSlug}", hubSlug ?? "ALL");
            return false;
        }
        finally
        {
            Semaphore.Release();
        }
    }

    private async Task<CategoryExploreRegistryDto> LoadRegistryInternalAsync(CancellationToken ct)
    {
        if (!File.Exists(_filePath))
        {
            var defaults = CategoryExploreRegistryDto.CreateDefaultRegistry();
            await SaveToFileAsync(defaults, ct);
            return defaults;
        }

        try
        {
            await using var stream = File.OpenRead(_filePath);
            var parsed = await JsonSerializer.DeserializeAsync<CategoryExploreRegistryDto>(stream, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }, ct);

            if (parsed == null || parsed.Hubs == null || parsed.Hubs.Count == 0)
            {
                parsed = CategoryExploreRegistryDto.CreateDefaultRegistry();
                await SaveToFileAsync(parsed, ct);
            }

            // Ensure any missing hubs from default are merged
            var defaults = CategoryExploreRegistryDto.CreateDefaultRegistry();
            var updated = false;
            foreach (var kvp in defaults.Hubs)
            {
                if (!parsed.Hubs.ContainsKey(kvp.Key))
                {
                    parsed.Hubs[kvp.Key] = kvp.Value;
                    updated = true;
                }
            }

            if (updated)
            {
                await SaveToFileAsync(parsed, ct);
            }

            return parsed;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading {File}. Falling back to defaults.", _filePath);
            var defaults = CategoryExploreRegistryDto.CreateDefaultRegistry();
            await SaveToFileAsync(defaults, ct);
            return defaults;
        }
    }

    private async Task<bool> SaveToFileAsync(CategoryExploreRegistryDto data, CancellationToken ct)
    {
        try
        {
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            await File.WriteAllTextAsync(_filePath, json, ct);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write Category Explore data to {File}", _filePath);
            return false;
        }
    }
}
