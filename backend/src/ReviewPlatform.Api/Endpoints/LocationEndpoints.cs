using ReviewPlatform.Api.Http;
using ReviewPlatform.Application.Features.Locations;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Api.Endpoints;

public static class LocationEndpoints
{
    public static IEndpointRouteBuilder MapLocationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/locations").WithTags("Locations").RequireAuthorization();
        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync).RequireAuthorization("TenantManagement").RequireAntiforgery();
        group.MapPut("/{id:guid}", UpdateAsync).RequireAuthorization("TenantManagement").RequireAntiforgery();
        group.MapPatch("/{id:guid}/active", SetActiveAsync).RequireAuthorization("TenantManagement")
            .RequireAntiforgery();
        return endpoints;
    }

    private static async Task<IResult> ListAsync(ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.Send(new ListLocationsQuery(), cancellationToken));

    private static async Task<IResult> CreateAsync(CreateLocationRequest request, ISender sender,
        CancellationToken cancellationToken) => (await sender.Send(new CreateLocationCommand(request.BusinessId,
        request.Name, request.GooglePlaceId, request.WhatsappNumber), cancellationToken))
        .ToHttpResult(created => Results.Created($"/api/v1/locations/{created.Id}", created));

    private static async Task<IResult> UpdateAsync(Guid id, UpdateLocationRequest request, ISender sender,
        CancellationToken cancellationToken) => (await sender.Send(new UpdateLocationCommand(id,
        request.Name, request.GooglePlaceId, request.WhatsappNumber), cancellationToken))
        .ToHttpResult(Results.Ok);

    private static async Task<IResult> SetActiveAsync(Guid id, SetActiveRequest request, ISender sender,
        CancellationToken cancellationToken) => (await sender.Send(new SetLocationActiveCommand(id,
        request.IsActive), cancellationToken)).ToHttpResult(_ => Results.NoContent());

    public sealed record CreateLocationRequest(Guid BusinessId, string Name, string? GooglePlaceId,
        string? WhatsappNumber);
    public sealed record UpdateLocationRequest(string Name, string? GooglePlaceId, string? WhatsappNumber);
    public sealed record SetActiveRequest(bool IsActive);
}
