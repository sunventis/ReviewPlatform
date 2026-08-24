using ReviewPlatform.Domain.Businesses;

namespace ReviewPlatform.Application.Features.Locations;

public sealed record LocationDto(Guid Id, Guid BusinessId, string Name, string? GooglePlaceId,
    string? WhatsappNumber, bool IsActive);

public interface ILocationRepository
{
    Task<IReadOnlyList<LocationDto>> ListForCurrentUserAsync(CancellationToken cancellationToken);
    Task<bool> HasCapacityAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<bool> CurrentUserCanManageAllAsync(CancellationToken cancellationToken);
    Task<bool> CurrentUserCanAccessAsync(Guid locationId, CancellationToken cancellationToken);
    Task<bool> BusinessExistsAsync(Guid businessId, CancellationToken cancellationToken);
    Task<Location?> FindAsync(Guid id, CancellationToken cancellationToken);
    void Add(Location location);
}
