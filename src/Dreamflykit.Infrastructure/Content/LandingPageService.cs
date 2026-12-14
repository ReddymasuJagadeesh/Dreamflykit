using Dreamflykit.Application.Content.Interfaces;
using Dreamflykit.Application.Content.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Contracts.Pages;
using Dreamflykit.Domain.Media;
using Dreamflykit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dreamflykit.Infrastructure.Content;

public sealed class LandingPageService : ILandingPageService
{
    private readonly DreamflykitDbContext _db;
    private readonly IMediaUrlService _urlService;

    public LandingPageService(
        DreamflykitDbContext db,
        IMediaUrlService urlService)
    {
        _db = db;
        _urlService = urlService;
    }

    public async Task<LandingPageDto?> GetPublishedBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug)) return null;

        var normalizedSlug = slug.Trim().ToLowerInvariant();
        var page = await _db.LandingPages
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Slug == normalizedSlug, cancellationToken);

        if (page is null || page.Status != LandingPageStatus.Published)
        {
            return null;
        }

        string? heroImageUrl = null;
        if (page.HeroMediaAssetId.HasValue)
        {
            var media = await _db.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == page.HeroMediaAssetId.Value, cancellationToken);
            if (media is not null)
            {
                heroImageUrl = _urlService.GetUrl(media.ObjectKey);
            }
        }

        return new LandingPageDto
        {
            Id = page.Id,
            Title = page.Title,
            Slug = page.Slug,
            Description = page.Description ?? string.Empty,
            HeroImageUrl = heroImageUrl,
            IsActive = page.Status == LandingPageStatus.Published
        };
    }

    public async Task<IReadOnlyList<LandingPageAdminDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var pages = await _db.LandingPages
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var mediaIds = pages.Where(p => p.HeroMediaAssetId.HasValue)
            .Select(p => p.HeroMediaAssetId!.Value)
            .Distinct()
            .ToList();

        var mediaMap = await _db.MediaAssets
            .AsNoTracking()
            .Where(m => mediaIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => _urlService.GetUrl(m.ObjectKey), cancellationToken);

        return pages.Select(p => new LandingPageAdminDto
        {
            Id = p.Id,
            Title = p.Title,
            Slug = p.Slug,
            HeroMediaAssetId = p.HeroMediaAssetId,
            HeroImageUrl = p.HeroMediaAssetId.HasValue && mediaMap.TryGetValue(p.HeroMediaAssetId.Value, out var url) ? url : null,
            Status = p.Status.ToString(),
            StartDateUtc = p.StartDateUtc,
            EndDateUtc = p.EndDateUtc
        }).ToList();
    }

    public async Task<LandingPageAdminDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var page = await _db.LandingPages
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (page is null) return null;

        string? heroUrl = null;
        if (page.HeroMediaAssetId.HasValue)
        {
            var media = await _db.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == page.HeroMediaAssetId.Value, cancellationToken);
            if (media is not null)
            {
                heroUrl = _urlService.GetUrl(media.ObjectKey);
            }
        }

        return new LandingPageAdminDto
        {
            Id = page.Id,
            Title = page.Title,
            Slug = page.Slug,
            HeroMediaAssetId = page.HeroMediaAssetId,
            HeroImageUrl = heroUrl,
            Status = page.Status.ToString(),
            StartDateUtc = page.StartDateUtc,
            EndDateUtc = page.EndDateUtc
        };
    }

    public async Task<bool> SlugExistsAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        return excludeId.HasValue
            ? await _db.LandingPages.AnyAsync(lp => lp.Slug == normalized && lp.Id != excludeId.Value, cancellationToken)
            : await _db.LandingPages.AnyAsync(lp => lp.Slug == normalized, cancellationToken);
    }

    public async Task CreateAsync(SaveLandingPageCommand command, CancellationToken cancellationToken = default)
    {
        var landingPage = new LandingPage(
            command.Title,
            command.Slug,
            command.ActorUserId);

        landingPage.Update(
            command.Title,
            command.Slug,
            null,
            command.HeroMediaAssetId == Guid.Empty ? null : command.HeroMediaAssetId,
            null,
            null,
            command.StartDateUtc,
            command.EndDateUtc,
            command.ActorUserId);

        if (command.Status == "Published")
        {
            landingPage.Publish(command.ActorUserId);
        }

        _db.LandingPages.Add(landingPage);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(SaveLandingPageCommand command, CancellationToken cancellationToken = default)
    {
        if (!command.Id.HasValue) return false;

        var page = await _db.LandingPages
            .FirstOrDefaultAsync(p => p.Id == command.Id.Value, cancellationToken);

        if (page is null) return false;

        page.Update(
            command.Title,
            command.Slug,
            null,
            command.HeroMediaAssetId == Guid.Empty ? null : command.HeroMediaAssetId,
            null,
            null,
            command.StartDateUtc,
            command.EndDateUtc,
            command.ActorUserId);

        if (command.Status == "Published") page.Publish(command.ActorUserId);
        else if (command.Status == "Archived") page.Archive(command.ActorUserId);
        else page.Unpublish(command.ActorUserId);

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var page = await _db.LandingPages
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (page is null) return false;

        _db.LandingPages.Remove(page);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
