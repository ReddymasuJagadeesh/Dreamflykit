namespace Dreamflykit.Application.Media.Interfaces;

public interface IHubMediaUploadService
{
    Task<string> SaveLocalAssetAsync(
        string[] webSubFolderSegments,
        string filePrefix,
        string fileExtension,
        Stream content,
        CancellationToken cancellationToken = default);
}
