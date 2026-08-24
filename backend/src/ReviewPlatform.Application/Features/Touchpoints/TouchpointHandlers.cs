using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Application.Features.Touchpoints;

public sealed class ListTouchpointsQueryHandler(ITouchpointRepository repository)
    : IRequestHandler<ListTouchpointsQuery, Result<IReadOnlyList<TouchpointDto>>>
{
    public async Task<Result<IReadOnlyList<TouchpointDto>>> Handle(ListTouchpointsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.LocationId.HasValue &&
            !await repository.CurrentUserCanAccessAsync(request.LocationId.Value, cancellationToken))
            return Result<IReadOnlyList<TouchpointDto>>.Failure(new Error("location.forbidden",
                "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));
        return Result<IReadOnlyList<TouchpointDto>>.Success(
            await repository.ListForCurrentUserAsync(request.LocationId, cancellationToken));
    }
}

public sealed class CreateTouchpointCommandHandler(ITouchpointRepository repository,
    ICurrentTenant tenant, IClock clock) : IRequestHandler<CreateTouchpointCommand, Result<TouchpointDto>>
{
    public async Task<Result<TouchpointDto>> Handle(CreateTouchpointCommand request,
        CancellationToken cancellationToken)
    {
        if (!tenant.Id.HasValue) return Failure("tenant.missing", "İşletme hesabı bilgisi zorunludur.", ErrorType.Forbidden);
        if (!await repository.HasCapacityAsync(tenant.Id.Value, cancellationToken))
            return Failure("touchpoint.quota_exceeded", "Masa kotası aşıldı.", ErrorType.Conflict);
        if (!await repository.CurrentUserCanAccessAsync(request.LocationId, cancellationToken))
            return Failure("location.forbidden", "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden);
        if (!await repository.LocationExistsAsync(request.LocationId, cancellationToken))
            return Failure("location.not_found", "Şube bulunamadı.", ErrorType.NotFound);
        var code = request.Code.Trim().ToUpperInvariant();
        if (await repository.CodeExistsAsync(request.LocationId, code, null, cancellationToken))
            return Failure("touchpoint.code_conflict", "Bu masa kodu seçilen şubede zaten kullanılıyor.", ErrorType.Conflict);
        var touchpoint = new Touchpoint(Guid.NewGuid(), tenant.Id.Value, request.LocationId,
            request.Name.Trim(), code, request.Type, clock.UtcNow);
        repository.Add(touchpoint);
        return Result<TouchpointDto>.Success(ToDto(touchpoint));
    }
    private static Result<TouchpointDto> Failure(string code, string message, ErrorType type) =>
        Result<TouchpointDto>.Failure(new Error(code, message, type));
    private static TouchpointDto ToDto(Touchpoint x) => new(x.Id, x.LocationId, x.Name, x.Code,
        x.Type, x.IsActive, x.CreatedAtUtc);
}

public sealed class UpdateTouchpointCommandHandler(ITouchpointRepository repository, IClock clock)
    : IRequestHandler<UpdateTouchpointCommand, Result<TouchpointDto>>
{
    public async Task<Result<TouchpointDto>> Handle(UpdateTouchpointCommand request,
        CancellationToken cancellationToken)
    {
        var touchpoint = await repository.FindAsync(request.Id, cancellationToken);
        if (touchpoint is null) return Result<TouchpointDto>.Failure(new Error("touchpoint.not_found",
            "Masa bulunamadı.", ErrorType.NotFound));
        if (!await repository.CurrentUserCanAccessAsync(touchpoint.LocationId, cancellationToken))
            return Result<TouchpointDto>.Failure(new Error("location.forbidden",
                "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));
        var code = request.Code.Trim().ToUpperInvariant();
        if (await repository.CodeExistsAsync(touchpoint.LocationId, code, request.Id, cancellationToken))
            return Result<TouchpointDto>.Failure(new Error("touchpoint.code_conflict",
                "Bu masa kodu seçilen şubede zaten kullanılıyor.", ErrorType.Conflict));
        touchpoint.Update(request.Name.Trim(), code, request.Type, clock.UtcNow);
        return Result<TouchpointDto>.Success(new(touchpoint.Id, touchpoint.LocationId,
            touchpoint.Name, touchpoint.Code, touchpoint.Type, touchpoint.IsActive, touchpoint.CreatedAtUtc));
    }
}

public sealed class SetTouchpointActiveCommandHandler(ITouchpointRepository repository, IClock clock)
    : IRequestHandler<SetTouchpointActiveCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(SetTouchpointActiveCommand request,
        CancellationToken cancellationToken)
    {
        var touchpoint = await repository.FindAsync(request.Id, cancellationToken);
        if (touchpoint is null) return Result<bool>.Failure(new Error("touchpoint.not_found",
            "Masa bulunamadı.", ErrorType.NotFound));
        if (!await repository.CurrentUserCanAccessAsync(touchpoint.LocationId, cancellationToken))
            return Result<bool>.Failure(new Error("location.forbidden",
                "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));
        touchpoint.SetActive(request.IsActive, clock.UtcNow);
        return Result<bool>.Success(true);
    }
}
