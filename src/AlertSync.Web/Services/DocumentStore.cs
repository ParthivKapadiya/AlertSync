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

        var root = Path.GetFullPath(Root);
        var resolved = ResolvePath(path, root);
        if (resolved.StartsWith(root, StringComparison.Ordinal) && File.Exists(resolved))
        {
            File.Delete(resolved);
        }
    }

    public FileStream? Open(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var root = Path.GetFullPath(Root);
        var resolved = ResolvePath(path, root);
        if (!resolved.StartsWith(root, StringComparison.Ordinal) || !File.Exists(resolved))
        {
            return null;
        }

        return File.OpenRead(resolved);
    }

    private static string ResolvePath(string? path, string root)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        var full = Path.GetFullPath(path);
        if (full.StartsWith(root, StringComparison.Ordinal) && File.Exists(full))
        {
            return full;
        }

        var fileName = Path.GetFileName(path);
        var dirName = Path.GetFileName(Path.GetDirectoryName(path) ?? string.Empty);
        if (!string.IsNullOrEmpty(dirName) && !string.IsNullOrEmpty(fileName))
        {
            var candidate = Path.GetFullPath(Path.Combine(root, dirName, fileName));
            if (candidate.StartsWith(root, StringComparison.Ordinal) && File.Exists(candidate))
            {
                return candidate;
            }
        }

        return full;
    }
}

public sealed record StoredFile(string StoredFileName, string StoragePath, string ContentType);
