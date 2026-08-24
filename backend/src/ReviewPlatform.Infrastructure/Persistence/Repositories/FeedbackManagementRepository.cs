using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.Feedback.Manage;
using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Feedback;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class FeedbackManagementRepository(ApplicationDbContext dbContext)
    : IFeedbackManagementRepository
{
    public async Task<FeedbackListResponse> ListAsync(Guid actorId, Guid? locationId,
        FeedbackStatus? status, int? rating, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var query = await ScopedFeedbackAsync(actorId, cancellationToken);
        if (locationId.HasValue) query = query.Where(x => x.LocationId == locationId.Value);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);
        if (rating.HasValue) query = query.Where(x => x.Rating == rating.Value);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Join(dbContext.Locations.AsNoTracking(), feedback => feedback.LocationId,
                location => location.Id, (feedback, location) => new { feedback, location })
            .Join(dbContext.Touchpoints.AsNoTracking(), item => item.feedback.TouchpointId,
                touchpoint => touchpoint.Id, (item, touchpoint) => new FeedbackListItemDto(
                    item.feedback.Id, item.feedback.Rating, item.feedback.Message,
                    item.feedback.Status, item.feedback.CreatedAtUtc, item.feedback.ResolvedAtUtc,
                    item.location.Id, item.location.Name, touchpoint.Id, touchpoint.Name))
            .ToListAsync(cancellationToken);
        return new(page, pageSize, total, items);
    }

    public async Task<FeedbackDetailsDto?> GetDetailsAsync(Guid feedbackId,
        CancellationToken cancellationToken)
    {
        var feedback = await dbContext.Feedback.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == feedbackId, cancellationToken);
        if (feedback is null) return null;
        var categories = await dbContext.FeedbackCategoryTags.AsNoTracking()
            .Where(x => x.FeedbackId == feedbackId).Select(x => x.Category)
            .ToListAsync(cancellationToken);
        var notes = await (from note in dbContext.FeedbackNotes.AsNoTracking()
            join user in dbContext.Users.AsNoTracking() on note.UserId equals user.Id
            where note.FeedbackId == feedbackId
            orderby note.CreatedAtUtc
            select new FeedbackNoteDto(note.Id, note.Text, note.CreatedAtUtc, note.UserId,
                user.DisplayName)).ToListAsync(cancellationToken);
        return new(feedback.Id, feedback.LocationId, feedback.TouchpointId, feedback.Rating,
            feedback.Message, feedback.ContactEmail, feedback.ContactPhone, feedback.ContactConsent,
            feedback.Status, feedback.AssignedToUserId, feedback.CreatedAtUtc, feedback.UpdatedAtUtc,
            feedback.ResolvedAtUtc, categories, notes);
    }

    public Task<CustomerFeedback?> FindFeedbackAsync(Guid feedbackId, bool tracking,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Feedback.AsQueryable();
        if (!tracking) query = query.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == feedbackId, cancellationToken);
    }

    public async Task<bool> CanUserAccessLocationAsync(Guid userId, Guid locationId,
        CancellationToken cancellationToken)
    {
        var membership = await dbContext.TenantMemberships.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId && x.IsActive, cancellationToken);
        if (membership is null) return false;
        if (membership.Role == TenantRole.TenantOwner || membership.AllLocations) return true;
        return await dbContext.UserLocationAccesses.AnyAsync(x =>
            x.MembershipId == membership.Id && x.LocationId == locationId, cancellationToken);
    }

    public void AddNote(FeedbackNote note) => dbContext.FeedbackNotes.Add(note);

    public async Task<FeedbackOverviewResponse> OverviewAsync(Guid actorId,
        CancellationToken cancellationToken)
    {
        var query = await ScopedFeedbackAsync(actorId, cancellationToken);
        var total = await query.CountAsync(cancellationToken);
        var average = total == 0 ? 0 : await query.AverageAsync(x => x.Rating, cancellationToken);
        var open = await query.CountAsync(x => x.Status == FeedbackStatus.New ||
            x.Status == FeedbackStatus.InReview, cancellationToken);
        var resolved = await query.CountAsync(x => x.Status == FeedbackStatus.Resolved,
            cancellationToken);
        var visibleLocationIds = query.Select(x => x.LocationId).Distinct();
        var googleClicks = await dbContext.ReviewLinkClicks.AsNoTracking()
            .CountAsync(x => visibleLocationIds.Contains(x.LocationId), cancellationToken);
        return new(total, Math.Round(average, 2), open, resolved, googleClicks);
    }

    private async Task<IQueryable<CustomerFeedback>> ScopedFeedbackAsync(Guid actorId,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Feedback.AsNoTracking();
        var membership = await dbContext.TenantMemberships.AsNoTracking()
            .SingleAsync(x => x.UserId == actorId, cancellationToken);
        if (membership.Role == TenantRole.TenantOwner || membership.AllLocations) return query;
        var allowedIds = dbContext.UserLocationAccesses.Where(x => x.MembershipId == membership.Id)
            .Select(x => x.LocationId);
        return query.Where(x => allowedIds.Contains(x.LocationId));
    }
}
