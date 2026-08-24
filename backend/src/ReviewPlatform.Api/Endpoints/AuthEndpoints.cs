using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.RateLimiting;
using ReviewPlatform.Api.Http;
using ReviewPlatform.Application.Features.Authentication;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Authorization;

namespace ReviewPlatform.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/auth").WithTags("Authentication");

        group.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Ok(new { token = tokens.RequestToken });
        }).AllowAnonymous();

        group.MapPost("/login", LoginAsync).AllowAnonymous().RequireAntiforgery();
        group.MapPost("/logout", LogoutAsync).RequireAuthorization().RequireAntiforgery();
        group.MapGet("/me", GetMe).RequireAuthorization();
        group.MapPost("/forgot-password", ForgotPasswordAsync).AllowAnonymous().RequireAntiforgery()
            .RequireRateLimiting("account-recovery");
        group.MapPost("/reset-password", ResetPasswordAsync).AllowAnonymous().RequireAntiforgery()
            .RequireRateLimiting("account-recovery");
        group.MapPost("/email-confirmation/request", RequestEmailConfirmationAsync).AllowAnonymous()
            .RequireAntiforgery().RequireRateLimiting("account-recovery");
        group.MapPost("/email-confirmation/confirm", ConfirmEmailAsync).AllowAnonymous()
            .RequireAntiforgery().RequireRateLimiting("account-recovery");
        return endpoints;
    }

    private static async Task<IResult> LoginAsync(LoginRequest request, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LoginCommand(request.Email, request.Password,
            request.TenantSlug, request.RememberMe), cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> LogoutAsync(ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LogoutCommand(), cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    private static IResult GetMe(ClaimsPrincipal principal) => Results.Ok(new
    {
        id = principal.FindFirstValue(ClaimTypes.NameIdentifier),
        email = principal.FindFirstValue(ClaimTypes.Email),
        displayName = principal.FindFirstValue(ClaimTypes.Name),
        tenantId = principal.FindFirstValue(CustomClaimTypes.TenantId),
        roles = principal.FindAll(ClaimTypes.Role).Select(x => x.Value).Distinct().ToArray()
    });

    private static async Task<IResult> ForgotPasswordAsync(AccountEmailRequest request, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ForgotPasswordCommand(request.Email, request.TenantSlug),
            cancellationToken);
        return result.ToHttpResult(_ => Results.Accepted());
    }

    private static async Task<IResult> ResetPasswordAsync(ResetPasswordRequest request, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ResetPasswordCommand(request.Email, request.Token,
            request.NewPassword), cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    private static async Task<IResult> RequestEmailConfirmationAsync(AccountEmailRequest request,
        ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RequestEmailConfirmationCommand(request.Email,
            request.TenantSlug), cancellationToken);
        return result.ToHttpResult(_ => Results.Accepted());
    }

    private static async Task<IResult> ConfirmEmailAsync(ConfirmEmailRequest request, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ConfirmEmailCommand(request.Email, request.Token),
            cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    public sealed record LoginRequest(string Email, string Password, string? TenantSlug,
        bool RememberMe = false);
    public sealed record AccountEmailRequest(string Email, string TenantSlug);
    public sealed record ResetPasswordRequest(string Email, string Token, string NewPassword);
    public sealed record ConfirmEmailRequest(string Email, string Token);
}
