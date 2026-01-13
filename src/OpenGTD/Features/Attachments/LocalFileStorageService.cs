namespace OpenGTD.Features.Attachments;

/// <summary>
/// File storage implementation using the local filesystem.
/// Stores files in a configurable directory with organized subfolders.
/// </summary>
public class LocalFileStorageService : IFileStorageService
{
    private readonly string _basePath;
    private readonly ILogger<LocalFileStorageService> _logger;

    public LocalFileStorageService(ILogger<LocalFileStorageService> logger)
        : this(logger, null)
    {
    }

    /// <summary>
    /// Constructor for testing with a custom base path.
    /// </summary>
    internal LocalFileStorageService(ILogger<LocalFileStorageService> logger, string? basePath)
    {
        _logger = logger;

        // Use provided path or default to AppData
        if (string.IsNullOrEmpty(basePath))
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _basePath = Path.Combine(appData, "OpenGTD", "attachments");
        }
        else
        {
            _basePath = basePath;
        }

        // Ensure directory exists
        Directory.CreateDirectory(_basePath);

        _logger.LogInformation("LocalFileStorageService initialized with base path: {BasePath}", _basePath);
    }

    public async Task<string> SaveFileAsync(Stream content, string fileName, string mimeType)
    {
        // Generate a unique storage path: YYYY/MM/guid_filename
        var now = DateTime.UtcNow;
        var guid = Guid.NewGuid().ToString("N")[..8]; // Short guid prefix
        var safeFileName = SanitizeFileName(fileName);
        var relativePath = Path.Combine(
            now.Year.ToString(),
            now.Month.ToString("D2"),
            $"{guid}_{safeFileName}");

        var fullPath = Path.Combine(_basePath, relativePath);
        var directory = Path.GetDirectoryName(fullPath)!;

        // Ensure directory exists
        Directory.CreateDirectory(directory);

        // Write file
        await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
        await content.CopyToAsync(fileStream);

        _logger.LogInformation("Saved file: {FileName} to {StoragePath}", fileName, relativePath);

        return relativePath;
    }

    public Task<Stream?> GetFileAsync(string storagePath)
    {
        var fullPath = GetValidatedFullPath(storagePath);
        if (fullPath == null) return Task.FromResult<Stream?>(null);

        if (!File.Exists(fullPath))
        {
            _logger.LogWarning("File not found: {StoragePath}", storagePath);
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read);
        return Task.FromResult<Stream?>(stream);
    }

    public Task<bool> DeleteFileAsync(string storagePath)
    {
        var fullPath = GetValidatedFullPath(storagePath);
        if (fullPath == null) return Task.FromResult(false);

        if (!File.Exists(fullPath))
        {
            _logger.LogWarning("Cannot delete, file not found: {StoragePath}", storagePath);
            return Task.FromResult(false);
        }

        try
        {
            File.Delete(fullPath);
            _logger.LogInformation("Deleted file: {StoragePath}", storagePath);

            // Try to clean up empty directories
            CleanupEmptyDirectories(Path.GetDirectoryName(fullPath)!);

            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file: {StoragePath}", storagePath);
            return Task.FromResult(false);
        }
    }

    public Task<bool> ExistsAsync(string storagePath)
    {
        var fullPath = GetValidatedFullPath(storagePath);
        if (fullPath == null) return Task.FromResult(false);

        return Task.FromResult(File.Exists(fullPath));
    }

    public string GetFullPath(string storagePath)
    {
        return GetValidatedFullPath(storagePath) ?? string.Empty;
    }

    /// <summary>
    /// Returns the validated full path, or null if the path would escape the base directory.
    /// </summary>
    private string? GetValidatedFullPath(string storagePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_basePath, storagePath));

        // Prevent path traversal attacks - ensure resolved path is within base directory
        if (!fullPath.StartsWith(_basePath + Path.DirectorySeparatorChar) && fullPath != _basePath)
        {
            _logger.LogWarning("Path traversal attempt detected: {StoragePath}", storagePath);
            return null;
        }

        return fullPath;
    }

    /// <summary>
    /// Sanitizes a filename to remove invalid characters.
    /// Uses explicit character list for cross-platform compatibility (Linux allows more chars than Windows).
    /// </summary>
    private static string SanitizeFileName(string fileName)
    {
        // Explicit list ensures files saved on Linux are accessible on Windows
        char[] invalid = ['<', '>', ':', '"', '/', '\\', '|', '?', '*', '\0'];
        var sanitized = string.Join("_", fileName.Split(invalid, StringSplitOptions.RemoveEmptyEntries));

        // Limit length
        if (sanitized.Length > 100)
        {
            var ext = Path.GetExtension(sanitized);
            var name = Path.GetFileNameWithoutExtension(sanitized);
            sanitized = name[..Math.Min(name.Length, 100 - ext.Length)] + ext;
        }

        return sanitized;
    }

    /// <summary>
    /// Removes empty directories up to the base path.
    /// </summary>
    private void CleanupEmptyDirectories(string directory)
    {
        try
        {
            while (directory != _basePath && Directory.Exists(directory))
            {
                if (Directory.GetFileSystemEntries(directory).Length == 0)
                {
                    Directory.Delete(directory);
                    directory = Path.GetDirectoryName(directory)!;
                }
                else
                {
                    break;
                }
            }
        }
        catch
        {
            // Ignore cleanup errors
        }
    }
}
