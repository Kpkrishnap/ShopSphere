using Microsoft.Extensions.Options;
using ShopSphere.Application.Common.Exceptions;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Infrastructure.Options;

namespace ShopSphere.Infrastructure.Storage;

public sealed class LocalFileStorageService(IOptions<StorageOptions> options) : IFileStorageService
{
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };

    private readonly StorageOptions _options = options.Value;

    public async Task<string> UploadAsync(
        Stream content,
        string fileName,
        string contentType,
        string folder,
        CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(fileName);
        if (!AllowedExtensions.Contains(ext))
            throw new BadRequestException($"File type '{ext}' is not permitted.");

        var safeFolder = new string(folder.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray());
        var targetDir = Path.Combine(AppContext.BaseDirectory, _options.BasePath, safeFolder);
        Directory.CreateDirectory(targetDir);

        var uniqueName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(targetDir, uniqueName);

        await using var fileStream = File.Create(fullPath);
        await content.CopyToAsync(fileStream, cancellationToken);

        return $"{_options.PublicBaseUrl.TrimEnd('/')}/{safeFolder}/{uniqueName}";
    }

    public Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileUrl)) return Task.CompletedTask;

        var relative = fileUrl.Replace(_options.PublicBaseUrl, string.Empty, StringComparison.OrdinalIgnoreCase)
            .TrimStart('/', '\\');
        var fullPath = Path.Combine(AppContext.BaseDirectory, _options.BasePath, relative);
        if (File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }
}

