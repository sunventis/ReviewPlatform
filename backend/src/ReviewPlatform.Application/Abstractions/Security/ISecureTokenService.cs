namespace ReviewPlatform.Application.Abstractions.Security;

public interface ISecureTokenService
{
    string Generate();
    string Hash(string token);
}
