using ReviewPlatform.Api.Http;
using ReviewPlatform.Application.Features.Operations;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Authorization;

namespace ReviewPlatform.Api.Endpoints;

public static class OperationsEndpoints
{
    public static IEndpointRouteBuilder MapOperationsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/operations").WithTags("Operations")
            .RequireAuthorization(policy => policy.RequireRole(PlatformRoles.PlatformAdmin));
        group.MapGet("/summary", SummaryAsync);
        group.MapGet("/outbox", ListOutboxAsync);
        group.MapPost("/outbox/{id:guid}/retry", RetryAsync).RequireAntiforgery();
        group.MapGet("/audit-logs", AuditLogsAsync);
        return endpoints;
    }

    private static async Task<IResult> SummaryAsync(ISender sender,
        CancellationToken cancellationToken) => Results.Ok(await sender.Send(
            new GetOperationsSummaryQuery(), cancellationToken));

    private static async Task<IResult> ListOutboxAsync(ISender sender,
        bool deadLetterOnly = false, int page = 1, int pageSize = 50,
        CancellationToken cancellationToken = default) => Results.Ok(await sender.Send(
            new ListOutboxQuery(deadLetterOnly, page, pageSize), cancellationToken));

    private static async Task<IResult> RetryAsync(Guid id, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RetryOutboxCommand(id), cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    private static async Task<IResult> AuditLogsAsync(ISender sender, Guid? tenantId,
        string? entityType, int page = 1, int pageSize = 50,
        CancellationToken cancellationToken = default) => Results.Ok(await sender.Send(
            new ListAuditLogsQuery(tenantId, entityType, page, pageSize), cancellationToken));
}
