using Dreamflykit.Application.Content.Interfaces;
using Dreamflykit.Application.Content.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dreamflykit.Infrastructure.Content;

public sealed class HomepageSectionAdminService : IHomepageSectionAdminService
{
    private readonly DreamflykitDbContext _db;
    private readonly IMediaUrlService _urlService;

    public HomepageSectionAdminService(
        DreamflykitDbContext db,
        IMediaUrlService urlService)
    {
        _db = db;
        _urlService = urlService;
    }

    public async Task<IReadOnlyList<HomepageSectionAdminDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var sections = await _db.HomepageSections
            .AsNoTracking()
            .OrderBy(s => s.DisplayOrder)
            .ToListAsync(cancellationToken);

        var mediaIds = sections.Where(s => s.MediaAssetId.HasValue)
            .Select(s => s.MediaAssetId!.Value)
            .Distinct()
            .ToList();

        var mediaMap = await _db.MediaAssets
            .AsNoTracking()
            .Where(m => mediaIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => _urlService.GetUrl(m.ObjectKey), cancellationToken);

        return sections.Select(s => new HomepageSectionAdminDto
        {
            Id = s.Id,
            SectionKey = s.SectionKey.ToString(),
            MediaAssetId = s.MediaAssetId,
            ImageUrl = s.MediaAssetId.HasValue && mediaMap.TryGetValue(s.MediaAssetId.Value, out var url) ? url : null,
            Title = s.Title,
            Subtitle = s.Subtitle,
            DisplayOrder = s.DisplayOrder,
            IsActive = s.IsActive,
            IsPublished = s.IsPublished
        }).ToList();
    }

    public async Task<HomepageSectionAdminDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var section = await _db.HomepageSections
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (section is null) return null;

        string? currentImageUrl = null;
        if (section.MediaAssetId.HasValue)
        {
            var media = await _db.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == section.MediaAssetId.Value, cancellationToken);
            if (media is not null)
            {
                currentImageUrl = _urlService.GetUrl(media.ObjectKey);
            }
        }

        return new HomepageSectionAdminDto
        {
            Id = section.Id,
            SectionKey = section.SectionKey.ToString(),
            MediaAssetId = section.MediaAssetId,
            ImageUrl = currentImageUrl,
            Title = section.Title,
            Subtitle = section.Subtitle,
            DisplayOrder = section.DisplayOrder,
            IsActive = section.IsActive,
            IsPublished = section.IsPublished
        };
    }

    public async Task<bool> UpdateAsync(SaveHomepageSectionCommand command, CancellationToken cancellationToken = default)
    {
        var section = await _db.HomepageSections
            .FirstOrDefaultAsync(s => s.Id == command.Id, cancellationToken);

        if (section is null) return false;

        section.Update(
            command.Title,
            command.Subtitle,
            null,
            command.DisplayOrder,
            command.MediaAssetId == Guid.Empty ? null : command.MediaAssetId,
            null,
            null,
            command.ActorUserId);

        if (command.IsPublished) section.Publish(command.ActorUserId);
        else section.Unpublish(command.ActorUserId);

        if (command.IsActive) section.Activate();
        else section.Deactivate();

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
