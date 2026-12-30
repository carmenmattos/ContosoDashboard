using Microsoft.Extensions.Options;

namespace ContosoDashboard.Services;

public sealed class DocumentStorageOptions
{
    public string LocalApplicationDataDirectory { get; set; } = "App_Data/Documents";
}

public interface IDocumentStorageService
{
    Task<string> WriteAsync(string storageKey, Stream content, CancellationToken cancellationToken = default);
    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}

public sealed class DocumentStorageService : IDocumentStorageService
{
    private readonly string _root;

    public DocumentStorageService(IWebHostEnvironment environment, IOptions<DocumentStorageOptions> options)
    {
        _root = Path.Combine(environment.ContentRootPath, options.Value.LocalApplicationDataDirectory);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> WriteAsync(string storageKey, Stream content, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(storageKey)) throw new ArgumentException("Storage key is required.", nameof(storageKey));
        if (storageKey.Contains('/') || storageKey.Contains('\\') || storageKey.Contains("..")) throw new ArgumentException("Invalid storage key.", nameof(storageKey));

        var path = Path.Combine(_root, storageKey);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(output, cancellationToken);
        await output.FlushAsync(cancellationToken);
        return path;
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(storageKey) || storageKey.Contains('/') || storageKey.Contains('\\') || storageKey.Contains(".."))
            return Task.FromResult<Stream?>(null);
        var path = Path.Combine(_root, storageKey);
        return Task.FromResult<Stream?>(File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read) : null);
    }

    public Task<bool> DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(storageKey) || storageKey.Contains('/') || storageKey.Contains('\\') || storageKey.Contains(".."))
            return Task.FromResult(false);
        var path = Path.Combine(_root, storageKey);
        if (!File.Exists(path)) return Task.FromResult(true);
        try { File.Delete(path); return Task.FromResult(!File.Exists(path)); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult(false);
        }
    }
}
