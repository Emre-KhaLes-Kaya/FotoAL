using System.Security.Cryptography;
using System.Text;

namespace FotoAL.Api.Services;

public interface IStorageService
{
    Task<string> SaveAsync(Stream stream, string extension, CancellationToken ct = default);
    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct = default);
    string CreateSignedToken(Guid fileAssetId, Guid userId, TimeSpan validFor);
    bool ValidateSignedToken(string token, Guid fileAssetId, out Guid userId);
}

public class LocalPrivateStorageService : IStorageService
{
    private readonly string _basePath;
    private readonly byte[] _signingKey;

    public LocalPrivateStorageService(IConfiguration config)
    {
        _basePath = Path.GetFullPath(config["Storage:LocalBasePath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "private-storage"));
        Directory.CreateDirectory(_basePath);
        var secret = config["Jwt:Key"] ?? "FotoAL_Dev_Fallback_Secret_Key_32_Chars_Minimum!";
        _signingKey = Encoding.UTF8.GetBytes(secret);
    }

    public async Task<string> SaveAsync(Stream stream, string extension, CancellationToken ct = default)
    {
        var safeExt = extension.StartsWith('.') ? extension.ToLowerInvariant() : "." + extension.ToLowerInvariant();
        var subDir = DateTime.UtcNow.ToString("yyyy/MM");
        var dirPath = Path.Combine(_basePath, subDir);
        Directory.CreateDirectory(dirPath);

        var fileName = $"{Guid.NewGuid():N}{safeExt}";
        var storageKey = Path.Combine(subDir, fileName).Replace('\\', '/');
        var fullPath = Path.Combine(_basePath, storageKey);

        await using var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await stream.CopyToAsync(fs, ct);
        return storageKey;
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct = default)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_basePath, storageKey));
        if (!fullPath.StartsWith(_basePath, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
            return Task.FromResult<Stream?>(null);

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<Stream?>(stream);
    }

    public string CreateSignedToken(Guid fileAssetId, Guid userId, TimeSpan validFor)
    {
        var exp = DateTimeOffset.UtcNow.Add(validFor).ToUnixTimeSeconds();
        var payload = $"{fileAssetId:N}|{userId:N}|{exp}";
        var sig = ComputeHmac(payload);
        var raw = $"{payload}|{sig}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(raw))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    public bool ValidateSignedToken(string token, Guid fileAssetId, out Guid userId)
    {
        userId = Guid.Empty;
        try
        {
            var padded = token.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2: padded += "=="; break;
                case 3: padded += "="; break;
            }
            var raw = Encoding.UTF8.GetString(Convert.FromBase64String(padded));
            var parts = raw.Split('|');
            if (parts.Length != 4) return false;

            if (!Guid.TryParseExact(parts[0], "N", out var assetId) || assetId != fileAssetId) return false;
            if (!Guid.TryParseExact(parts[1], "N", out userId)) return false;
            if (!long.TryParse(parts[2], out var exp)) return false;
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > exp) return false;

            var payload = $"{parts[0]}|{parts[1]}|{parts[2]}";
            var expectedSig = ComputeHmac(payload);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(parts[3]),
                Encoding.UTF8.GetBytes(expectedSig));
        }
        catch
        {
            return false;
        }
    }

    private string ComputeHmac(string payload)
    {
        using var hmac = new HMACSHA256(_signingKey);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }
}
