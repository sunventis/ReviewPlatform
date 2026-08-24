using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Businesses;

namespace ReviewPlatform.Application.Features.Locations;

public sealed class ListLocationsQueryHandler(ILocationRepository repository)
    : IRequestHandler<ListLocationsQuery, IReadOnlyList<LocationDto>>
{
    public Task<IReadOnlyList<LocationDto>> Handle(ListLocationsQuery request,
        CancellationToken cancellationToken) => repository.ListForCurrentUserAsync(cancellationToken);
}

public sealed class CreateLocationCommandHandler(ILocationRepository repository,
    ICurrentTenant tenant, IClock clock) : IRequestHandler<CreateLocationCommand, Result<LocationDto>>
{
    public async Task<Result<LocationDto>> Handle(CreateLocationCommand request,
        CancellationToken cancellationToken)
    {
        if (!tenant.Id.HasValue) return Result<LocationDto>.Failure(new Error("tenant.missing",
            "İşletme hesabı bilgisi zorunludur.", ErrorType.Forbidden));
        if (!await repository.HasCapacityAsync(tenant.Id.Value, cancellationToken))
            return Result<LocationDto>.Failure(new Error("location.quota_exceeded",
                "Şube kotası aşıldı.", ErrorType.Conflict));
        if (!await repository.CurrentUserCanManageAllAsync(cancellationToken))
            return Result<LocationDto>.Failure(new Error("location.forbidden",
                "Bu işletme için şube oluşturma yetkiniz yok.", ErrorType.Forbidden));
        if (!await repository.BusinessExistsAsync(request.BusinessId, cancellationToken))
            return Result<LocationDto>.Failure(new Error("business.not_found",
                "İşletme bulunamadı.", ErrorType.NotFound));
        var location = new Location(Guid.NewGuid(), tenant.Id.Value, request.BusinessId,
            request.Name.Trim(), request.GooglePlaceId, request.WhatsappNumber, clock.UtcNow);
        repository.Add(location);
        return Result<LocationDto>.Success(ToDto(location));
    }

    private static LocationDto ToDto(Location x) => new(x.Id, x.BusinessId, x.Name,
        x.GooglePlaceId, x.WhatsappNumber, x.IsActive);
}

public sealed class UpdateLocationCommandHandler(ILocationRepository repository, IClock clock)
    : IRequestHandler<UpdateLocationCommand, Result<LocationDto>>
{
    public async Task<Result<LocationDto>> Handle(UpdateLocationCommand request,
        CancellationToken cancellationToken)
    {
        var location = await repository.FindAsync(request.Id, cancellationToken);
        if (location is null) return Result<LocationDto>.Failure(new Error("location.not_found",
            "Şube bulunamadı.", ErrorType.NotFound));
        if (!await repository.CurrentUserCanAccessAsync(location.Id, cancellationToken))
            return Result<LocationDto>.Failure(new Error("location.forbidden",
                "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));
        location.Update(request.Name.Trim(), request.GooglePlaceId, request.WhatsappNumber, clock.UtcNow);
        return Result<LocationDto>.Success(new(location.Id, location.BusinessId, location.Name,
            location.GooglePlaceId, location.WhatsappNumber, location.IsActive));
    }
}

public sealed class SetLocationActiveCommandHandler(ILocationRepository repository, IClock clock)
    : IRequestHandler<SetLocationActiveCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(SetLocationActiveCommand request,
        CancellationToken cancellationToken)
    {
        var location = await repository.FindAsync(request.Id, cancellationToken);
        if (location is null) return Result<bool>.Failure(new Error("location.not_found",
            "Şube bulunamadı.", ErrorType.NotFound));
        if (!await repository.CurrentUserCanAccessAsync(location.Id, cancellationToken))
            return Result<bool>.Failure(new Error("location.forbidden",
                "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));
        location.SetActive(request.IsActive, clock.UtcNow);
        return Result<bool>.Success(true);
    }
}
