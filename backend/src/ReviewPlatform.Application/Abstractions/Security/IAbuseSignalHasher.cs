namespace ReviewPlatform.Application.Abstractions.Security;

public interface IAbuseSignalHasher
{
    string HashDeviceIdentifier(string deviceIdentifier);
    string HashIpAddress(string ipAddress);
}
