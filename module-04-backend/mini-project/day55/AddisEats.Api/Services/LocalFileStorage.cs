namespace AddisEats.Api.Services;

public class LocalFileStorage : IFileStorage
{
    private readonly string _folderPath;

    public LocalFileStorage()
    {
        var localFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localFolder))
        {
            throw new InvalidOperationException("Local application storage is not available.");
        }

        _folderPath = Path.GetFullPath(Path.Combine(localFolder, "AddisEats", "Uploads"));
    }

    public async Task<string> SaveAsync(
        Stream content, string storedName, CancellationToken cancellationToken)
    {
        var filePath = GetSafePath(storedName);
        Directory.CreateDirectory(_folderPath);

        var temporaryName = $"{Guid.NewGuid():N}.tmp";
        var temporaryPath = GetSafePath(temporaryName);

        try
        {
            await using (var output = new FileStream(
                temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                81920, useAsync: true))
            {
                await content.CopyToAsync(output, cancellationToken);
            }

            File.Move(temporaryPath, filePath);
            return storedName;
        }
        catch
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }

            throw;
        }
    }

    public Task<Stream?> OpenAsync(string storedName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var filePath = GetSafePath(storedName);

        try
        {
            Stream stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return Task.FromResult<Stream?>(stream);
        }
        catch (FileNotFoundException)
        {
            return Task.FromResult<Stream?>(null);
        }
        catch (DirectoryNotFoundException)
        {
            return Task.FromResult<Stream?>(null);
        }
    }

    public Task DeleteAsync(string storedName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var filePath = GetSafePath(storedName);
        File.Delete(filePath);
        return Task.CompletedTask;
    }

    private string GetSafePath(string storedName)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_folderPath, storedName));
        var folderPrefix = _folderPath.TrimEnd(Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(folderPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The stored file name is not valid.");
        }

        return fullPath;
    }
}
