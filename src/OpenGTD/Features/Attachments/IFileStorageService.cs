namespace OpenGTD.Features.Attachments;

/// <summary>
/// Abstraction for file storage operations.
/// Allows swapping between local filesystem, cloud blob storage, etc.
/// </summary>
public interface IFileStorageService
{
    /// <summary>
    /// Saves a file and returns the storage path/identifier.
    /// </summary>
    /// <param name="content">File content stream.</param>
    /// <param name="fileName">Original filename.</param>
    /// <param name="mimeType">MIME type of the file.</param>
    /// <returns>Storage path that can be used to retrieve the file later.</returns>
    Task<string> SaveFileAsync(Stream content, string fileName, string mimeType);

    /// <summary>
    /// Retrieves a file by its storage path.
    /// </summary>
    /// <param name="storagePath">Path returned from SaveFileAsync.</param>
    /// <returns>Stream containing the file content, or null if not found.</returns>
    Task<Stream?> GetFileAsync(string storagePath);

    /// <summary>
    /// Deletes a file by its storage path.
    /// </summary>
    /// <param name="storagePath">Path returned from SaveFileAsync.</param>
    /// <returns>True if deleted, false if not found.</returns>
    Task<bool> DeleteFileAsync(string storagePath);

    /// <summary>
    /// Checks if a file exists at the given storage path.
    /// </summary>
    /// <param name="storagePath">Path to check.</param>
    /// <returns>True if exists.</returns>
    Task<bool> ExistsAsync(string storagePath);

    /// <summary>
    /// Gets the full system path or URL for a stored file.
    /// Used for opening files in external applications.
    /// </summary>
    /// <param name="storagePath">Storage path.</param>
    /// <returns>Full path or URL.</returns>
    string GetFullPath(string storagePath);
}
