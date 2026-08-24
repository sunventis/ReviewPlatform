namespace ReviewPlatform.Application.Abstractions.Links;

public interface IPublicAppLinkBuilder
{
    string Survey(string rawToken);
    string PasswordReset(string email, string token, string tenantSlug);
    string EmailConfirmation(string email, string token, string tenantSlug);
    string Invitation(string token);
}
