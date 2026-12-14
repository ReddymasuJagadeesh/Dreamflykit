using System.Text.Json;
using Dreamflykit.Application.Content.Interfaces;
using Dreamflykit.Application.Content.Models;
using Microsoft.AspNetCore.Hosting;

namespace Dreamflykit.Infrastructure.Content;

public sealed class HeroSliderSettingsService : IHeroSliderSettingsService
{
    private readonly IWebHostEnvironment _env;

    public HeroSliderSettingsService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task<HeroSliderSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var path = GetSettingsFilePath();
            if (File.Exists(path))
            {
                var json = await File.ReadAllTextAsync(path, cancellationToken);
                using var doc = JsonDocument.Parse(json);
                var duration = doc.RootElement.TryGetProperty("SlideDurationSeconds", out var dProp) ? dProp.GetInt32() : 5;
                var autoPlay = !doc.RootElement.TryGetProperty("AutoPlay", out var aProp) || aProp.GetBoolean();
                return new HeroSliderSettingsDto(Math.Clamp(duration, 2, 30), autoPlay);
            }
        }
        catch
        {
            // fallback
        }

        return new HeroSliderSettingsDto(5, true);
    }

    public async Task SaveSettingsAsync(int slideDurationSeconds, bool autoPlay, CancellationToken cancellationToken = default)
    {
        try
        {
            var path = GetSettingsFilePath();
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var data = new
            {
                SlideDurationSeconds = Math.Clamp(slideDurationSeconds, 2, 30),
                AutoPlay = autoPlay,
                UpdatedAtUtc = DateTime.UtcNow
            };
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(path, json, cancellationToken);
        }
        catch
        {
            // ignore
        }
    }

    private string GetSettingsFilePath()
    {
        var webRoot = !string.IsNullOrWhiteSpace(_env.WebRootPath)
            ? _env.WebRootPath
            : Path.Combine(AppContext.BaseDirectory, "wwwroot");
        return Path.Combine(webRoot, "data", "hero_slider_settings.json");
    }
}
