using System.Security.Claims;
using ReviewPlatform.Api.Http;
using ReviewPlatform.Application.Features.Users;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Authorization;

namespace ReviewPlatform.Api.Endpoints;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/users").WithTags("Users").RequireAuthorization();
        group.MapGet("/", ListAsync).RequireAuthorization("TenantManagement");
        group.MapPost("/invitations", InviteAsync).RequireAuthorization("TenantManagement")
            .RequireAntiforgery();
        group.MapPatch("/{membershipId:guid}", UpdateMembershipAsync)
            .RequireAuthorization("TenantManagement").RequireAntiforgery();
        group.MapPatch("/{membershipId:guid}/active", SetActiveAsync)
            .RequireAuthorization("TenantManagement").RequireAntiforgery();
        group.MapPost("/{membershipId:guid}/revoke-sessions", RevokeSessionsAsync)
            .RequireAuthorization("TenantManagement").RequireAntiforgery();
        endpoints.MapPost("/api/v1/invitations/accept", AcceptInvitationAsync)
            .WithTags("Invitations").AllowAnonymous().RequireAntiforgery();
        return endpoints;
    }

    private static async Task<IResult> ListAsync(ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.Send(new ListUsersQuery(), cancellationToken));

    private static async Task<IResult> InviteAsync(ClaimsPrincipal principal,
        CreateInvitationRequest request, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateInvitationCommand(request.Email, request.Role,
            request.AllLocations, request.LocationIds, ActorId(principal),
            principal.IsInRole(PlatformRoles.Manager)), cancellationToken);
        return result.ToHttpResult(value => Results.Created(
            $"/api/v1/users/invitations/{value.Id}", value));
    }

    private static async Task<IResult> AcceptInvitationAsync(AcceptInvitationRequest request,
        ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new AcceptInvitationCommand(request.Token,
            request.DisplayName, request.Password), cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> UpdateMembershipAsync(Guid membershipId,
        ClaimsPrincipal principal, UpdateMembershipRequest request, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateMembershipCommand(membershipId, request.Role,
            request.AllLocations, request.LocationIds, principal.IsInRole(PlatformRoles.Manager)),
            cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    private static async Task<IResult> SetActiveAsync(Guid membershipId,
        SetMembershipActiveRequest request, ClaimsPrincipal principal, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SetMembershipActiveCommand(membershipId,
            request.IsActive, ActorId(principal)), cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    private static async Task<IResult> RevokeSessionsAsync(Guid membershipId,
        ClaimsPrincipal principal, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RevokeUserSessionsCommand(membershipId,
            ActorId(principal)), cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    private static Guid ActorId(ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public sealed record CreateInvitationRequest(string Email, TenantRole Role, bool AllLocations,
        IReadOnlyCollection<Guid>? LocationIds);
    public sealed record AcceptInvitationRequest(string Token, string DisplayName, string Password);
    public sealed record UpdateMembershipRequest(TenantRole Role, bool AllLocations,
        IReadOnlyCollection<Guid>? LocationIds);
    public sealed record SetMembershipActiveRequest(bool IsActive);
}
