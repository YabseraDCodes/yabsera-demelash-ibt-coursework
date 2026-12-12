namespace AddisEats.Api.Services;

public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string storedName, CancellationToken cancellationToken);
    Task<Stream?> OpenAsync(string storedName, CancellationToken cancellationToken);
    Task DeleteAsync(string storedName, CancellationToken cancellationToken);
}
