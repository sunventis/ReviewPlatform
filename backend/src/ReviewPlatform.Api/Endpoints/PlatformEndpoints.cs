using System.Security.Claims;
using ReviewPlatform.Api.Http;
using ReviewPlatform.Application.Features.Platform;
using ReviewPlatform.Application.Features.Tenants.Create;
using ReviewPlatform.Application.Features.Tenants.CreateOwnerOnboarding;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Subscriptions;

namespace ReviewPlatform.Api.Endpoints;

public static class PlatformEndpoints
{
    public static IEndpointRouteBuilder MapPlatformEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGroup("/api/v1/setup").WithTags("Setup")
            .MapPost("/bootstrap", BootstrapAsync).AllowAnonymous().RequireAntiforgery();

        var platform = endpoints.MapGroup("/api/v1/platform").WithTags("Platform")
            .RequireAuthorization(policy => policy.RequireRole(PlatformRoles.PlatformAdmin));
        platform.MapPost("/tenants", CreateTenantAsync).RequireAntiforgery();
        platform.MapGet("/tenants", ListTenantsAsync);
        platform.MapPost("/tenants/{id:guid}/owner-onboarding", CreateOwnerOnboardingAsync)
            .RequireAntiforgery();
        platform.MapPatch("/tenants/{id:guid}/active", SetTenantActiveAsync).RequireAntiforgery();
        platform.MapPut("/tenants/{id:guid}/subscription", UpdateSubscriptionAsync)
            .RequireAntiforgery();
        platform.MapGet("/tenants/{id:guid}/usage", UsageAsync);
        platform.MapGet("/tenants/{id:guid}/support-diagnostics", SupportDiagnosticsAsync);
        return endpoints;
    }

    private static async Task<IResult> BootstrapAsync(HttpContext context, BootstrapRequest request,
        ISender sender, CancellationToken cancellationToken)
    {
        var suppliedKey = context.Request.Headers["X-Bootstrap-Key"].ToString();
        var result = await sender.Send(new BootstrapAdminCommand(suppliedKey, request.Email,
            request.DisplayName, request.Password), cancellationToken);
        return result.ToHttpResult(admin => Results.Created("/api/v1/platform/tenants", admin));
    }

    private static async Task<IResult> CreateTenantAsync(CreateTenantRequest request, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateTenantCommand(request.Name, request.Slug,
            request.OwnerEmail, request.OwnerDisplayName), cancellationToken);
        return result.ToHttpResult(created => Results.Created(
            $"/api/v1/platform/tenants/{created.Id}", created));
    }

    private static async Task<IResult> ListTenantsAsync(ISender sender,
        CancellationToken cancellationToken) => Results.Ok(await sender.Send(
            new ListPlatformTenantsQuery(), cancellationToken));

    private static async Task<IResult> CreateOwnerOnboardingAsync(Guid id, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateOwnerOnboardingCommand(id), cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> SetTenantActiveAsync(Guid id, SetTenantActiveRequest request,
        ClaimsPrincipal principal, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SetTenantActiveCommand(id, request.IsActive,
            ActorId(principal)), cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    private static async Task<IResult> UpdateSubscriptionAsync(Guid id,
        UpdateSubscriptionRequest request, ClaimsPrincipal principal, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateTenantSubscriptionCommand(id, request.Plan,
            request.Status, request.MaxUsers, request.MaxLocations, request.MaxTouchpoints,
            request.MonthlyFeedbackLimit, request.PeriodStartUtc, request.PeriodEndUtc,
            ActorId(principal)), cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    private static async Task<IResult> UsageAsync(Guid id, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetTenantUsageQuery(id), cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> SupportDiagnosticsAsync(Guid id, ClaimsPrincipal principal,
        ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSupportDiagnosticsQuery(id, ActorId(principal)),
            cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static Guid ActorId(ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public sealed record BootstrapRequest(string Email, string DisplayName, string Password);
    public sealed record CreateTenantRequest(string Name, string Slug, string OwnerEmail,
        string OwnerDisplayName);
    public sealed record SetTenantActiveRequest(bool IsActive);
    public sealed record UpdateSubscriptionRequest(PlanCode Plan, SubscriptionStatus Status,
        int MaxUsers, int MaxLocations, int MaxTouchpoints, int MonthlyFeedbackLimit,
        DateTimeOffset PeriodStartUtc, DateTimeOffset PeriodEndUtc);
}
