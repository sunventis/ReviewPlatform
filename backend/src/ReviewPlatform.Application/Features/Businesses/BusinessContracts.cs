using ReviewPlatform.Domain.Businesses;

namespace ReviewPlatform.Application.Features.Businesses;

public sealed record BusinessDto(Guid Id, string Name, string Slug, bool IsActive,
    DateTimeOffset CreatedAtUtc, DateTimeOffset? UpdatedAtUtc = null);

public interface IBusinessRepository
{
    Task<IReadOnlyList<BusinessDto>> ListAsync(CancellationToken cancellationToken);
    Task<BusinessDto?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<Business?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> SlugExistsAsync(string slug, Guid? exceptId, CancellationToken cancellationToken);
    void Add(Business business);
}
