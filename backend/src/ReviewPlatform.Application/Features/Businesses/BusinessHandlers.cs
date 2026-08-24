using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Businesses;

namespace ReviewPlatform.Application.Features.Businesses;

public sealed class ListBusinessesQueryHandler(IBusinessRepository repository)
    : IRequestHandler<ListBusinessesQuery, IReadOnlyList<BusinessDto>>
{
    public Task<IReadOnlyList<BusinessDto>> Handle(ListBusinessesQuery request,
        CancellationToken cancellationToken) => repository.ListAsync(cancellationToken);
}

public sealed class GetBusinessQueryHandler(IBusinessRepository repository)
    : IRequestHandler<GetBusinessQuery, Result<BusinessDto>>
{
    public async Task<Result<BusinessDto>> Handle(GetBusinessQuery request,
        CancellationToken cancellationToken)
    {
        var business = await repository.GetAsync(request.Id, cancellationToken);
        return business is null
            ? Result<BusinessDto>.Failure(new Error("business.not_found", "İşletme bulunamadı.", ErrorType.NotFound))
            : Result<BusinessDto>.Success(business);
    }
}

public sealed class CreateBusinessCommandHandler(IBusinessRepository repository,
    ICurrentTenant tenant, IClock clock) : IRequestHandler<CreateBusinessCommand, Result<BusinessDto>>
{
    public async Task<Result<BusinessDto>> Handle(CreateBusinessCommand request,
        CancellationToken cancellationToken)
    {
        if (!tenant.Id.HasValue) return Result<BusinessDto>.Failure(new Error("tenant.missing",
            "İşletme hesabı bilgisi zorunludur.", ErrorType.Forbidden));
        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await repository.SlugExistsAsync(slug, null, cancellationToken))
            return Result<BusinessDto>.Failure(new Error("business.slug_conflict",
                "Bu işletme kodu zaten kullanılıyor.", ErrorType.Conflict));
        var business = new Business(Guid.NewGuid(), tenant.Id.Value, request.Name.Trim(), slug, clock.UtcNow);
        repository.Add(business);
        return Result<BusinessDto>.Success(new(business.Id, business.Name, business.Slug,
            business.IsActive, business.CreatedAtUtc));
    }
}

public sealed class UpdateBusinessCommandHandler(IBusinessRepository repository, IClock clock)
    : IRequestHandler<UpdateBusinessCommand, Result<BusinessDto>>
{
    public async Task<Result<BusinessDto>> Handle(UpdateBusinessCommand request,
        CancellationToken cancellationToken)
    {
        var business = await repository.FindAsync(request.Id, cancellationToken);
        if (business is null) return Result<BusinessDto>.Failure(new Error("business.not_found",
            "İşletme bulunamadı.", ErrorType.NotFound));
        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await repository.SlugExistsAsync(slug, request.Id, cancellationToken))
            return Result<BusinessDto>.Failure(new Error("business.slug_conflict",
                "Bu işletme kodu zaten kullanılıyor.", ErrorType.Conflict));
        business.Update(request.Name.Trim(), slug, clock.UtcNow);
        return Result<BusinessDto>.Success(new(business.Id, business.Name, business.Slug,
            business.IsActive, business.CreatedAtUtc, business.UpdatedAtUtc));
    }
}

public sealed class SetBusinessActiveCommandHandler(IBusinessRepository repository, IClock clock)
    : IRequestHandler<SetBusinessActiveCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(SetBusinessActiveCommand request,
        CancellationToken cancellationToken)
    {
        var business = await repository.FindAsync(request.Id, cancellationToken);
        if (business is null) return Result<bool>.Failure(new Error("business.not_found",
            "İşletme bulunamadı.", ErrorType.NotFound));
        business.SetActive(request.IsActive, clock.UtcNow);
        return Result<bool>.Success(true);
    }
}
