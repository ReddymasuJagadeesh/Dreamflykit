using Dreamflykit.Application.Content.Interfaces;
using Dreamflykit.Application.Content.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Domain.Media;
using Dreamflykit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dreamflykit.Infrastructure.Content;

public sealed class BannerAdminService : IBannerAdminService
{
    private readonly DreamflykitDbContext _db;
    private readonly IMediaUrlService _urlService;
    private readonly IHeroSliderSettingsService _sliderSettingsService;

    public BannerAdminService(
        DreamflykitDbContext db,
        IMediaUrlService urlService,
        IHeroSliderSettingsService sliderSettingsService)
    {
        _db = db;
        _urlService = urlService;
        _sliderSettingsService = sliderSettingsService;
    }

    public async Task<(IReadOnlyList<BannerAdminDto> Banners, int ActiveLiveCount, HeroSliderSettingsDto SliderSettings)> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var banners = await _db.Banners
            .AsNoTracking()
            .OrderBy(b => b.DisplayOrder)
            .ToListAsync(cancellationToken);

        var mediaIds = banners.Where(b => b.MediaAssetId.HasValue)
            .Select(b => b.MediaAssetId!.Value)
            .Distinct()
            .ToList();

        var mediaMap = await _db.MediaAssets
            .AsNoTracking()
            .Where(m => mediaIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => _urlService.GetUrl(m.ObjectKey), cancellationToken);

        var now = DateTime.UtcNow;
        var liveHeroCounter = 0;

        var dtoList = banners.Select(b =>
        {
            var isEligible = b.IsActive && b.IsPublished &&
                             (!b.StartDateUtc.HasValue || b.StartDateUtc.Value <= now) &&
                             (!b.EndDateUtc.HasValue || b.EndDateUtc.Value >= now) &&
                             b.MediaAssetId.HasValue;

            var isLiveInHero = false;
            if (isEligible && liveHeroCounter < 12)
            {
                isLiveInHero = true;
                liveHeroCounter++;
            }

            return new BannerAdminDto
            {
                Id = b.Id,
                MediaAssetId = b.MediaAssetId,
                ImageUrl = b.MediaAssetId.HasValue && mediaMap.TryGetValue(b.MediaAssetId.Value, out var url) ? url : string.Empty,
                Title = b.Title,
                Subtitle = b.Subtitle,
                CtaText = b.CtaText,
                CtaUrl = b.CtaUrl,
                DisplayOrder = b.DisplayOrder,
                IsActive = b.IsActive,
                IsPublished = b.IsPublished,
                StartDateUtc = b.StartDateUtc,
                EndDateUtc = b.EndDateUtc,
                IsLiveInHero = isLiveInHero
            };
        }).ToList();

        var settings = await _sliderSettingsService.GetSettingsAsync(cancellationToken);
        return (dtoList, liveHeroCounter, settings);
    }

    public async Task<int> GetNextDisplayOrderAsync(CancellationToken cancellationToken = default)
        => (await _db.Banners.MaxAsync(b => (int?)b.DisplayOrder, cancellationToken) ?? 0) + 1;

    public async Task<BannerAdminDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var banner = await _db.Banners
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        if (banner is null) return null;

        string? currentImageUrl = null;
        if (banner.MediaAssetId.HasValue)
        {
            var media = await _db.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == banner.MediaAssetId.Value, cancellationToken);
            if (media is not null)
            {
                currentImageUrl = _urlService.GetUrl(media.ObjectKey);
            }
        }

        return new BannerAdminDto
        {
            Id = banner.Id,
            MediaAssetId = banner.MediaAssetId,
            ImageUrl = currentImageUrl,
            Title = banner.Title,
            Subtitle = banner.Subtitle,
            CtaText = banner.CtaText,
            CtaUrl = banner.CtaUrl,
            DisplayOrder = banner.DisplayOrder,
            IsActive = banner.IsActive,
            IsPublished = banner.IsPublished,
            StartDateUtc = banner.StartDateUtc,
            EndDateUtc = banner.EndDateUtc
        };
    }

    public async Task CreateAsync(SaveBannerCommand command, CancellationToken cancellationToken = default)
    {
        var mediaId = command.MediaAssetId == Guid.Empty ? null : command.MediaAssetId;

        var banner = new Banner(
            command.Title,
            mediaId,
            command.DisplayOrder,
            command.ActorUserId);

        banner.Update(
            command.Title,
            command.Subtitle,
            command.CtaText,
            command.CtaUrl,
            command.DisplayOrder,
            command.StartDateUtc,
            command.EndDateUtc,
            mediaId,
            command.ActorUserId);

        if (command.IsPublished) banner.Publish(command.ActorUserId);
        if (!command.IsActive) banner.Deactivate();

        _db.Banners.Add(banner);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(SaveBannerCommand command, CancellationToken cancellationToken = default)
    {
        if (!command.Id.HasValue) return false;

        var banner = await _db.Banners
            .FirstOrDefaultAsync(b => b.Id == command.Id.Value, cancellationToken);

        if (banner is null) return false;

        var mediaId = command.MediaAssetId == Guid.Empty ? null : command.MediaAssetId;

        banner.Update(
            command.Title,
            command.Subtitle,
            command.CtaText,
            command.CtaUrl,
            command.DisplayOrder,
            command.StartDateUtc,
            command.EndDateUtc,
            mediaId,
            command.ActorUserId);

        if (command.IsPublished) banner.Publish(command.ActorUserId);
        else banner.Unpublish(command.ActorUserId);

        if (command.IsActive) banner.Activate();
        else banner.Deactivate();

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<(bool Found, string? Title, bool IsActive)> ToggleActiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var banner = await _db.Banners.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (banner is null) return (false, null, false);

        if (banner.IsActive) banner.Deactivate();
        else banner.Activate();

        await _db.SaveChangesAsync(cancellationToken);
        return (true, banner.Title, banner.IsActive);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var banner = await _db.Banners.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (banner is null) return false;

        _db.Banners.Remove(banner);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
