using AddisEats.Api.Common;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public class PhotoService
{
    private const long MaximumFileSize = 5 * 1024 * 1024;

    private static readonly Dictionary<string, string> AllowedTypes = new()
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    };

    private readonly IFileStorage _fileStorage;

    public PhotoService(IFileStorage fileStorage)
    {
        _fileStorage = fileStorage;
    }

    public async Task<Result<UploadedPhoto>> SaveAsync(
        IFormFile? file, CancellationToken cancellationToken)
    {
        if (file == null)
        {
            return Result<UploadedPhoto>.Fail("FILE_REQUIRED", "Choose a photo to upload.", 400);
        }

        if (file.Length == 0)
        {
            return Result<UploadedPhoto>.Fail("FILE_EMPTY", "The uploaded file is empty.", 400);
        }

        if (file.Length > MaximumFileSize)
        {
            return Result<UploadedPhoto>.Fail("FILE_TOO_LARGE", "The maximum photo size is 5 MB.", 413);
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedTypes.TryGetValue(extension, out var expectedType))
        {
            return Result<UploadedPhoto>.Fail(
                "FILE_EXTENSION_NOT_ALLOWED", "Only JPEG, PNG, and WebP photos are accepted.", 400);
        }

        if (!string.Equals(file.ContentType, expectedType, StringComparison.OrdinalIgnoreCase))
        {
            return Result<UploadedPhoto>.Fail(
                "FILE_CONTENT_TYPE_NOT_ALLOWED", "The declared content type does not match the file extension.", 400);
        }

        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var bytesRead = 0;
        while (bytesRead < header.Length)
        {
            var count = await stream.ReadAsync(header.AsMemory(bytesRead), cancellationToken);
            if (count == 0)
            {
                break;
            }

            bytesRead += count;
        }

        stream.Position = 0;
        if (!HasValidSignature(extension, header, bytesRead))
        {
            return Result<UploadedPhoto>.Fail(
                "FILE_SIGNATURE_INVALID", "The file contents are not a valid image type.", 400);
        }

        var storedName = $"{Guid.NewGuid():N}{extension}";
        var savedName = await _fileStorage.SaveAsync(stream, storedName, cancellationToken);

        return Result<UploadedPhoto>.Ok(new UploadedPhoto
        {
            StoredName = savedName,
            OriginalName = Path.GetFileName(file.FileName),
            ContentType = expectedType
        });
    }

    private static bool HasValidSignature(string extension, byte[] header, int bytesRead)
    {
        if (extension is ".jpg" or ".jpeg")
        {
            return bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        }

        if (extension == ".png")
        {
            var signature = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            return bytesRead >= signature.Length && header.Take(signature.Length).SequenceEqual(signature);
        }

        if (extension == ".webp")
        {
            return bytesRead >= 12 &&
                   System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF" &&
                   System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WEBP";
        }

        return false;
    }
}
