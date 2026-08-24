using System.Security.Claims;
using ReviewPlatform.Api.Http;
using ReviewPlatform.Application.Features.Feedback.Manage;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Feedback;

namespace ReviewPlatform.Api.Endpoints;

public static class FeedbackEndpoints
{
    public static IEndpointRouteBuilder MapFeedbackEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/feedback").WithTags("Feedback")
            .RequireAuthorization();
        group.MapGet("/", ListAsync).RequireAuthorization("FeedbackRead");
        group.MapGet("/overview", OverviewAsync);
        group.MapGet("/{id:guid}", GetAsync).RequireAuthorization("FeedbackRead");
        group.MapPatch("/{id:guid}/status", ChangeStatusAsync)
            .RequireAuthorization("FeedbackManagement").RequireAntiforgery();
        group.MapPost("/{id:guid}/notes", AddNoteAsync)
            .RequireAuthorization("FeedbackManagement").RequireAntiforgery();
        return endpoints;
    }

    private static async Task<IResult> ListAsync(ClaimsPrincipal principal, ISender sender,
        Guid? locationId, FeedbackStatus? status, int? rating, int page = 1, int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new ListFeedbackQuery(ActorId(principal), locationId,
            status, rating, page, pageSize), cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> GetAsync(Guid id, ClaimsPrincipal principal, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetFeedbackQuery(ActorId(principal), id), cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> ChangeStatusAsync(Guid id,
        ChangeFeedbackStatusRequest request, ClaimsPrincipal principal, ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ChangeFeedbackStatusCommand(ActorId(principal), id,
            request.Status, request.AssignedToUserId), cancellationToken);
        return result.ToHttpResult(_ => Results.NoContent());
    }

    private static async Task<IResult> AddNoteAsync(Guid id, AddFeedbackNoteRequest request,
        ClaimsPrincipal principal, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new AddFeedbackNoteCommand(ActorId(principal), id,
            request.Text), cancellationToken);
        return result.ToHttpResult(note => Results.Created(
            $"/api/v1/feedback/{id}/notes/{note.Id}", note));
    }

    private static async Task<IResult> OverviewAsync(ClaimsPrincipal principal, ISender sender,
        CancellationToken cancellationToken) => Results.Ok(await sender.Send(
            new GetFeedbackOverviewQuery(ActorId(principal)), cancellationToken));

    private static Guid ActorId(ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public sealed record ChangeFeedbackStatusRequest(FeedbackStatus Status, Guid? AssignedToUserId);
    public sealed record AddFeedbackNoteRequest(string Text);
}
