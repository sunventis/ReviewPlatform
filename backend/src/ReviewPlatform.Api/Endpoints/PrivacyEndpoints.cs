using System.Security.Claims;
using ReviewPlatform.Api.Http;
using ReviewPlatform.Application.Features.Privacy;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Authorization;

namespace ReviewPlatform.Api.Endpoints;

public static class PrivacyEndpoints
{
    public static IEndpointRouteBuilder MapPrivacyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/privacy").WithTags("Privacy")
            .RequireAuthorization();
        group.MapPost("/feedback/{id:guid}/anonymize", AnonymizeAsync)
            .RequireAuthorization("TenantManagement").RequireAntiforgery();
        group.MapPost("/tenant-export", ExportAsync).RequireAntiforgery()
            .RequireAuthorization(policy => policy.RequireRole(PlatformRoles.TenantOwner));
        return endpoints;
    }

    private static async Task<IResult> AnonymizeAsync(Guid id, ClaimsPrincipal principal,
        ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new AnonymizeFeedbackCommand(id, ActorId(principal)),
            cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    private static async Task<IResult> ExportAsync(ClaimsPrincipal principal, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ExportTenantDataCommand(ActorId(principal)),
            cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static Guid ActorId(ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
