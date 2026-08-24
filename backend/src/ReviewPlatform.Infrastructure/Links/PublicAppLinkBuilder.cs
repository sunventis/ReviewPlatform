using Microsoft.Extensions.Configuration;
using ReviewPlatform.Application.Abstractions.Links;

namespace ReviewPlatform.Infrastructure.Links;

internal sealed class PublicAppLinkBuilder(IConfiguration configuration) : IPublicAppLinkBuilder
{
    private string BaseUrl => configuration["PublicApp:BaseUrl"]?.TrimEnd('/')
        ?? throw new InvalidOperationException("PublicApp:BaseUrl is missing.");

    public string Survey(string rawToken) => $"{BaseUrl}/survey/{Uri.EscapeDataString(rawToken)}";

    public string PasswordReset(string email, string token, string tenantSlug) =>
        $"{BaseUrl}/reset-password?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}&tenantSlug={Uri.EscapeDataString(tenantSlug)}";

    public string EmailConfirmation(string email, string token, string tenantSlug) =>
        $"{BaseUrl}/confirm-email?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}&tenantSlug={Uri.EscapeDataString(tenantSlug)}";

    public string Invitation(string token) =>
        $"{BaseUrl}/accept-invitation?token={Uri.EscapeDataString(token)}";
}
