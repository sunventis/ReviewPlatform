using Microsoft.AspNetCore.RateLimiting;
using ReviewPlatform.Api.Http;
using ReviewPlatform.Application.Features.Feedback.Submit;
using ReviewPlatform.Application.Features.PublicSurveys;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Feedback;

namespace ReviewPlatform.Api.Endpoints;

public static class PublicSurveyEndpoints
{
    public static IEndpointRouteBuilder MapPublicSurveyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/public").WithTags("Public Surveys").AllowAnonymous()
            .RequireRateLimiting("public-survey");
        group.MapGet("/surveys/{qrToken}", ResolveSurveyAsync);
        group.MapPost("/surveys/{qrToken}/sessions", StartSessionAsync);
        group.MapPost("/survey-sessions/feedback", SubmitFeedbackAsync);
        group.MapPost("/survey-sessions/review-link-click", TrackReviewClickAsync);
        return endpoints;
    }

    private static async Task<IResult> ResolveSurveyAsync(string qrToken, ISender sender,
        CancellationToken cancellationToken) => (await sender.Send(new ResolveSurveyQuery(qrToken),
        cancellationToken)).ToHttpResult(Results.Ok);

    private static async Task<IResult> StartSessionAsync(string qrToken, StartSessionRequest request,
        HttpContext httpContext, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new StartSurveySessionCommand(qrToken, request.DeviceIdentifier,
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        cancellationToken)).ToHttpResult(started => Results.Created(
        $"/api/v1/public/survey-sessions/{started.Id}", new
        {
            started.SessionToken,
            started.ExpiresAtUtc
        }));

    private static async Task<IResult> SubmitFeedbackAsync(SubmitFeedbackRequest request,
        ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SubmitFeedbackCommand(request.SessionToken, request.Rating,
            request.Message, request.Categories, request.ContactEmail, request.ContactPhone,
            request.ContactConsent, request.ConsentTextVersion), cancellationToken);
        return result.ToHttpResult(submitted => Results.Ok(new
        {
            submitted.Id,
            submitted.Status,
            submitted.GoogleReviewUrl,
            submitted.PrivateContactUrl,
            note = submitted.GoogleReviewUrl is null
                ? "Bu gönderim için Google değerlendirme bağlantısı sunulmadı."
                : "Bu gönderim için Google değerlendirme bağlantısı kullanılabilir."
        }));
    }

    private static async Task<IResult> TrackReviewClickAsync(SessionAccessRequest request,
        ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new TrackReviewLinkClickCommand(request.SessionToken), cancellationToken))
        .ToHttpResult(_ => Results.NoContent());

    public sealed record SubmitFeedbackRequest(string SessionToken, int Rating, string? Message,
        IReadOnlyCollection<FeedbackCategory>? Categories, string? ContactEmail,
        string? ContactPhone, bool ContactConsent, string? ConsentTextVersion = null);
    public sealed record SessionAccessRequest(string SessionToken);
    public sealed record StartSessionRequest(string DeviceIdentifier);
}
