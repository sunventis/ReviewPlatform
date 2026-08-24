using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.Businesses;
using ReviewPlatform.Domain.Businesses;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class BusinessRepository(ApplicationDbContext dbContext) : IBusinessRepository
{
    public async Task<IReadOnlyList<BusinessDto>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Businesses.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new BusinessDto(x.Id, x.Name, x.Slug, x.IsActive, x.CreatedAtUtc, x.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
    public Task<BusinessDto?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Businesses.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new BusinessDto(x.Id, x.Name, x.Slug, x.IsActive, x.CreatedAtUtc, x.UpdatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken);
    public Task<Business?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Businesses.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    public Task<bool> SlugExistsAsync(string slug, Guid? exceptId, CancellationToken cancellationToken) =>
        dbContext.Businesses.AnyAsync(x => x.Slug == slug && (!exceptId.HasValue || x.Id != exceptId.Value),
            cancellationToken);
    public void Add(Business business) => dbContext.Businesses.Add(business);
}
