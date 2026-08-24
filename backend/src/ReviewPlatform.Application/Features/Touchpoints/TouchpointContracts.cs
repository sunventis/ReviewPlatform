using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Application.Features.Touchpoints;

public sealed record TouchpointDto(Guid Id, Guid LocationId, string Name, string Code,
    TouchpointType Type, bool IsActive, DateTimeOffset CreatedAtUtc);

public interface ITouchpointRepository
{
    Task<IReadOnlyList<TouchpointDto>> ListForCurrentUserAsync(Guid? locationId,
        CancellationToken cancellationToken);
    Task<bool> HasCapacityAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<bool> CurrentUserCanAccessAsync(Guid locationId, CancellationToken cancellationToken);
    Task<bool> LocationExistsAsync(Guid locationId, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(Guid locationId, string code, Guid? exceptId,
        CancellationToken cancellationToken);
    Task<Touchpoint?> FindAsync(Guid id, CancellationToken cancellationToken);
    void Add(Touchpoint touchpoint);
}
