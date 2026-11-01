namespace AlertSync.Web.Services;

public class DocumentStore
{
    private readonly IWebHostEnvironment _environment;

    public DocumentStore(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public string Root => Path.Combine(_environment.ContentRootPath, "App_Data", "files");

    public async Task<StoredFile> SaveAsync(string userId, IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var storedName = Guid.NewGuid().ToString("N") + extension;
        var directory = Path.Combine(Root, userId);
        Directory.CreateDirectory(directory);
        var path = Path.GetFullPath(Path.Combine(directory, storedName));
        if (!path.StartsWith(Path.GetFullPath(Root), StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The file path is outside private storage.");
        }

        await using var stream = File.Create(path);
        await file.CopyToAsync(stream);
        return new StoredFile(storedName, path, UploadRules.ContentTypeFor(extension));
    }

    public void Delete(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var full = Path.GetFullPath(path);
        var root = Path.GetFullPath(Root);
        if (full.StartsWith(root, StringComparison.Ordinal) && File.Exists(full))
        {
            File.Delete(full);
        }
    }

    public FileStream? Open(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var full = Path.GetFullPath(path);
        var root = Path.GetFullPath(Root);
        if (!full.StartsWith(root, StringComparison.Ordinal) || !File.Exists(full))
        {
            return null;
        }

        return File.OpenRead(full);
    }
}

public sealed record StoredFile(string StoredFileName, string StoragePath, string ContentType);
