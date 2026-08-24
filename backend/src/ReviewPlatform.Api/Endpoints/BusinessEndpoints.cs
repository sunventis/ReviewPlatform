using ReviewPlatform.Api.Http;
using ReviewPlatform.Application.Features.Businesses;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Api.Endpoints;

public static class BusinessEndpoints
{
    public static IEndpointRouteBuilder MapBusinessEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/businesses").WithTags("Businesses")
            .RequireAuthorization();
        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/", CreateAsync).RequireAuthorization("TenantManagement").RequireAntiforgery();
        group.MapPut("/{id:guid}", UpdateAsync).RequireAuthorization("TenantManagement").RequireAntiforgery();
        group.MapPatch("/{id:guid}/active", SetActiveAsync).RequireAuthorization("TenantManagement")
            .RequireAntiforgery();
        return endpoints;
    }

    private static async Task<IResult> ListAsync(ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.Send(new ListBusinessesQuery(), cancellationToken));

    private static async Task<IResult> GetAsync(Guid id, ISender sender,
        CancellationToken cancellationToken) => (await sender.Send(new GetBusinessQuery(id),
        cancellationToken)).ToHttpResult(Results.Ok);

    private static async Task<IResult> CreateAsync(CreateBusinessRequest request, ISender sender,
        CancellationToken cancellationToken) => (await sender.Send(new CreateBusinessCommand(request.Name,
        request.Slug), cancellationToken)).ToHttpResult(created =>
        Results.Created($"/api/v1/businesses/{created.Id}", created));

    private static async Task<IResult> UpdateAsync(Guid id, UpdateBusinessRequest request, ISender sender,
        CancellationToken cancellationToken) => (await sender.Send(new UpdateBusinessCommand(id,
        request.Name, request.Slug), cancellationToken)).ToHttpResult(Results.Ok);

    private static async Task<IResult> SetActiveAsync(Guid id, SetActiveRequest request, ISender sender,
        CancellationToken cancellationToken) => (await sender.Send(new SetBusinessActiveCommand(id,
        request.IsActive), cancellationToken)).ToHttpResult(_ => Results.NoContent());

    public sealed record CreateBusinessRequest(string Name, string Slug);
    public sealed record UpdateBusinessRequest(string Name, string Slug);
    public sealed record SetActiveRequest(bool IsActive);
}
