using System.Text.Json;
using Dreamflykit.Application.Content.Interfaces;
using Dreamflykit.Application.Content.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Domain.Media;
using Dreamflykit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dreamflykit.Infrastructure.Content;

public sealed class HeaderAdAdminService : IHeaderAdAdminService
{
    private readonly DreamflykitDbContext _db;
    private readonly IMediaUrlService _urlService;

    public HeaderAdAdminService(
        DreamflykitDbContext db,
        IMediaUrlService urlService)
    {
        _db = db;
        _urlService = urlService;
    }

    public async Task<HeaderAdAdminDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var section = await _db.HomepageSections
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SectionKey == HomepageSectionKey.HeaderAdSpace, cancellationToken);

        if (section == null)
        {
            section = await _db.HomepageSections
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SectionKey == HomepageSectionKey.HeaderAdSlot1, cancellationToken);
        }

        string? imgUrl = null;
        if (section?.MediaAssetId.HasValue == true)
        {
            var asset = await _db.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == section.MediaAssetId.Value, cancellationToken);
            if (asset != null)
            {
                imgUrl = _urlService.GetUrl(asset.ObjectKey);
            }
        }

        var subtitle = section?.Subtitle;
        var badgeText = "SPECIAL OFFER";
        var displayMode = "Hybrid";
        var openInNewTab = false;

        if (!string.IsNullOrWhiteSpace(subtitle) && subtitle.TrimStart().StartsWith('{'))
        {
            try
            {
                using var doc = JsonDocument.Parse(subtitle);
                var root = doc.RootElement;
                if (root.TryGetProperty("sub", out var sProp)) subtitle = sProp.GetString();
                if (root.TryGetProperty("badge", out var bProp)) badgeText = bProp.GetString() ?? "SPECIAL OFFER";
                if (root.TryGetProperty("mode", out var mProp)) displayMode = mProp.GetString() ?? "Hybrid";
                if (root.TryGetProperty("blank", out var blProp)) openInNewTab = blProp.GetBoolean();
                if (root.TryGetProperty("img", out var imgProp) && string.IsNullOrWhiteSpace(imgUrl))
                {
                    imgUrl = imgProp.GetString();
                }
            }
            catch
            {
                // Fallback to raw subtitle
            }
        }
        else if (!string.IsNullOrWhiteSpace(subtitle) && subtitle.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
        {
            imgUrl = subtitle;
            subtitle = null;
        }

        return new HeaderAdAdminDto
        {
            Id = section?.Id,
            MediaAssetId = section?.MediaAssetId,
            CurrentImageUrl = imgUrl,
            Title = string.IsNullOrWhiteSpace(section?.Title) ? "Dreamflykit Special Offers" : section.Title,
            Subtitle = subtitle ?? "Exclusive student travel deals & partner perks",
            BadgeText = badgeText,
            RedirectUrl = string.IsNullOrWhiteSpace(section?.LinkUrl) ? "/study-abroad-hub" : section.LinkUrl,
            DisplayMode = displayMode,
            OpenInNewTab = openInNewTab,
            IsActive = section?.IsActive ?? true
        };
    }

    public async Task SaveAsync(SaveHeaderAdCommand command, CancellationToken cancellationToken = default)
    {
        var legacySlots = await _db.HomepageSections
            .Where(s => s.SectionKey == HomepageSectionKey.HeaderAdSlot1 || s.SectionKey == HomepageSectionKey.HeaderAdSlot2)
            .ToListAsync(cancellationToken);
        if (legacySlots.Count > 0)
        {
            _db.HomepageSections.RemoveRange(legacySlots);
        }

        var section = await _db.HomepageSections
            .FirstOrDefaultAsync(s => s.SectionKey == HomepageSectionKey.HeaderAdSpace, cancellationToken);

        var metadataObj = new
        {
            sub = command.Subtitle?.Trim(),
            badge = string.IsNullOrWhiteSpace(command.BadgeText) ? "SPECIAL OFFER" : command.BadgeText.Trim(),
            mode = string.IsNullOrWhiteSpace(command.DisplayMode) ? "Hybrid" : command.DisplayMode.Trim(),
            blank = command.OpenInNewTab,
            img = command.LocalSavedImagePath
        };
        var encodedMetadata = JsonSerializer.Serialize(metadataObj);

        if (section == null)
        {
            section = new HomepageSection(
                HomepageSectionKey.HeaderAdSpace,
                command.Title,
                8,
                command.ActorUserId);

            section.Update(
                command.Title,
                encodedMetadata,
                command.RedirectUrl,
                8,
                command.RemoveExistingImage ? null : command.MediaAssetId,
                null,
                null,
                command.ActorUserId);

            section.Publish(command.ActorUserId);
            if (!command.IsActive) section.Deactivate();

            _db.HomepageSections.Add(section);
        }
        else
        {
            var assetIdToUse = command.RemoveExistingImage ? null : (command.MediaAssetId ?? section.MediaAssetId);

            section.Update(
                command.Title,
                encodedMetadata,
                command.RedirectUrl,
                section.DisplayOrder,
                assetIdToUse,
                null,
                null,
                command.ActorUserId);

            section.Publish(command.ActorUserId);

            if (command.IsActive) section.Activate();
            else section.Deactivate();
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
