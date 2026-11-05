using Microsoft.AspNetCore.Hosting;
using Shop.Application.Common;

namespace Shop.Infrastructure.Services;

public class LocalStorageService : IFileStorageService
{
    private readonly string _uploadDirectory;
    private readonly string _relativeUrlPrefix = "/uploads/products";

    public LocalStorageService(IWebHostEnvironment webHostEnvironment)
    {
        var webRoot = webHostEnvironment.WebRootPath ?? Path.Combine(webHostEnvironment.ContentRootPath, "wwwroot");
        _uploadDirectory = Path.Combine(webRoot, "uploads", "products");

        if (!Directory.Exists(_uploadDirectory))
        {
            Directory.CreateDirectory(_uploadDirectory);
        }
    }

    public async Task<string> UploadAsync(Stream stream, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var safeFileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(_uploadDirectory, safeFileName);

        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
            await stream.CopyToAsync(fileStream, cancellationToken);
        }

        return $"{_relativeUrlPrefix}/{safeFileName}";
    }

    public Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileUrl)) return Task.CompletedTask;

        var fileName = Path.GetFileName(fileUrl);
        var filePath = Path.Combine(_uploadDirectory, fileName);

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        return Task.CompletedTask;
    }
}
