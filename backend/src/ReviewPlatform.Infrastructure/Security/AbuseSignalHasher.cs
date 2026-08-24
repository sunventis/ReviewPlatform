using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using ReviewPlatform.Application.Abstractions.Security;

namespace ReviewPlatform.Infrastructure.Security;

internal sealed class AbuseSignalHasher : IAbuseSignalHasher
{
    private readonly byte[] _key;

    public AbuseSignalHasher(IConfiguration configuration)
    {
        var pepper = configuration["Security:AbuseSignalPepper"];
        if (string.IsNullOrWhiteSpace(pepper) || pepper.Length < 32)
            throw new InvalidOperationException(
                "Security:AbuseSignalPepper en az 32 karakter olarak yapılandırılmalıdır.");
        _key = Encoding.UTF8.GetBytes(pepper);
    }

    public string HashDeviceIdentifier(string deviceIdentifier) => Hash($"device:{deviceIdentifier}");
    public string HashIpAddress(string ipAddress) => Hash($"ip:{ipAddress}");

    private string Hash(string value) => Convert.ToHexString(
        HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(value)));
}
