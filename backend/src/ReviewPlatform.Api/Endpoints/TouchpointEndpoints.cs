using System.Security.Claims;
using ReviewPlatform.Domain.Surveys;
using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Application.Features.QrCodes.Create;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Api.Http;
using ReviewPlatform.Application.Features.Touchpoints;
using ReviewPlatform.Application.Features.QrCodes.Manage;

namespace ReviewPlatform.Api.Endpoints;

public static class TouchpointEndpoints
{
    public static IEndpointRouteBuilder MapTouchpointEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var touchpoints = endpoints.MapGroup("/api/v1/touchpoints")
            .WithTags("Touchpoints").RequireAuthorization();
        touchpoints.MapGet("/", ListAsync);
        touchpoints.MapPost("/", CreateAsync).RequireAuthorization("TenantManagement").RequireAntiforgery();
        touchpoints.MapPut("/{id:guid}", UpdateAsync).RequireAuthorization("TenantManagement").RequireAntiforgery();
        touchpoints.MapPatch("/{id:guid}/active", SetTouchpointActiveAsync)
            .RequireAuthorization("TenantManagement").RequireAntiforgery();

        var qr = endpoints.MapGroup("/api/v1/qr-codes")
            .WithTags("QR Codes").RequireAuthorization("TenantManagement");
        qr.MapGet("/", ListQrAsync);
        qr.MapPost("/", CreateQrAsync).RequireAntiforgery();
        qr.MapPost("/{id:guid}/revoke", RevokeQrAsync).RequireAntiforgery();
        return endpoints;
    }

    private static async Task<IResult> ListAsync(Guid? locationId, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ListTouchpointsQuery(locationId), cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> CreateAsync(CreateTouchpointRequest request, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateTouchpointCommand(request.LocationId, request.Name,
            request.Code, request.Type), cancellationToken);
        return result.ToHttpResult(created => Results.Created($"/api/v1/touchpoints/{created.Id}", created));
    }

    private static async Task<IResult> UpdateAsync(Guid id, UpdateTouchpointRequest request,
        ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateTouchpointCommand(id, request.Name, request.Code,
            request.Type), cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> SetTouchpointActiveAsync(Guid id, SetActiveRequest request,
        ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SetTouchpointActiveCommand(id, request.IsActive),
            cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    private static async Task<IResult> ListQrAsync(Guid? touchpointId, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ListQrCodesQuery(touchpointId), cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> CreateQrAsync(CreateQrRequest request, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateQrCodeCommand(request.TouchpointId,
            request.ExpiresAtUtc), cancellationToken);
        return result.ToHttpResult(created => Results.Created($"/api/v1/qr-codes/{created.Id}", new
        {
            created.Id, created.TouchpointId, created.TokenPrefix, created.ExpiresAtUtc,
            created.SurveyUrl,
            note = "Güvenli QR bağlantısı yalnızca bir kez gösterilir. Bağlantıyı şimdi kaydedin veya QR kodu yazdırın."
        }));
    }

    private static async Task<IResult> RevokeQrAsync(Guid id, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RevokeQrCodeCommand(id), cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    public sealed record CreateTouchpointRequest(Guid LocationId, string Name, string Code, TouchpointType Type);
    public sealed record UpdateTouchpointRequest(string Name, string Code, TouchpointType Type);
    public sealed record CreateQrRequest(Guid TouchpointId, DateTimeOffset? ExpiresAtUtc);
    public sealed record SetActiveRequest(bool IsActive);
}
