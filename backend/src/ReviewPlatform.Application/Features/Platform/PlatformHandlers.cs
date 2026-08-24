using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Platform;

public sealed class BootstrapAdminCommandHandler(IPlatformBootstrapGateway bootstrap, IClock clock)
    : IRequestHandler<BootstrapAdminCommand, Result<BootstrapAdminResponse>>
{
    public async Task<Result<BootstrapAdminResponse>> Handle(BootstrapAdminCommand request,
        CancellationToken cancellationToken)
    {
        if (!bootstrap.IsKeyValid(request.SuppliedKey))
            return Result<BootstrapAdminResponse>.Failure(new Error("bootstrap.not_available",
                "İstenen kayıt bulunamadı.", ErrorType.NotFound));
        if (await bootstrap.AdminExistsAsync(cancellationToken))
            return Result<BootstrapAdminResponse>.Failure(new Error("bootstrap.admin_exists",
                "Platform yöneticisi zaten mevcut.", ErrorType.Conflict));
        var email = request.Email.Trim();
        var created = await bootstrap.CreateAdminAsync(email, request.DisplayName.Trim(),
            request.Password, clock.UtcNow, cancellationToken);
        return created.Succeeded
            ? Result<BootstrapAdminResponse>.Success(new(created.UserId!.Value, email,
                request.DisplayName.Trim()))
            : Result<BootstrapAdminResponse>.Failure(new Error("bootstrap.creation_failed",
                "Platform yöneticisi oluşturulamadı.", ErrorType.Validation, created.Errors));
    }
}

public sealed class ListPlatformTenantsQueryHandler(IPlatformManagementRepository repository)
    : IRequestHandler<ListPlatformTenantsQuery, IReadOnlyList<PlatformTenantDto>>
{
    public Task<IReadOnlyList<PlatformTenantDto>> Handle(ListPlatformTenantsQuery request,
        CancellationToken cancellationToken) => repository.ListTenantsAsync(cancellationToken);
}

public sealed class SetTenantActiveCommandHandler(IPlatformManagementRepository repository,
    ITenantContextInitializer tenantInitializer, IClock clock)
    : IRequestHandler<SetTenantActiveCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(SetTenantActiveCommand request,
        CancellationToken cancellationToken)
    {
        var tenant = await repository.FindTenantAsync(request.TenantId, cancellationToken);
        if (tenant is null) return NotFound();
        tenantInitializer.Set(tenant.Id);
        tenant.SetActive(request.IsActive, clock.UtcNow);
        repository.AddAudit(tenant.Id, request.ActorId,
            request.IsActive ? "TenantActivated" : "TenantSuspended", tenant.Id, clock.UtcNow);
        return Result<bool>.Success(true);
    }
    private static Result<bool> NotFound() => Result<bool>.Failure(new Error("tenant.not_found",
        "İşletme hesabı bulunamadı.", ErrorType.NotFound));
}

public sealed class UpdateTenantSubscriptionCommandHandler(IPlatformManagementRepository repository,
    ITenantContextInitializer tenantInitializer, IClock clock)
    : IRequestHandler<UpdateTenantSubscriptionCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(UpdateTenantSubscriptionCommand request,
        CancellationToken cancellationToken)
    {
        var subscription = await repository.FindSubscriptionAsync(request.TenantId, true,
            cancellationToken);
        if (subscription is null) return Result<bool>.Failure(new Error("subscription.not_found",
            "Abonelik bulunamadı.", ErrorType.NotFound));
        try
        {
            subscription.Change(request.Plan, request.Status, request.MaxUsers, request.MaxLocations,
                request.MaxTouchpoints, request.MonthlyFeedbackLimit, request.PeriodStartUtc,
                request.PeriodEndUtc, clock.UtcNow);
        }
        catch (ArgumentException exception)
        {
            return Result<bool>.Failure(new Error("subscription.invalid", exception.Message,
                ErrorType.Validation));
        }
        tenantInitializer.Set(request.TenantId);
        repository.AddAudit(request.TenantId, request.ActorId, "SubscriptionChanged",
            subscription.Id, clock.UtcNow);
        return Result<bool>.Success(true);
    }
}

public sealed class GetTenantUsageQueryHandler(IPlatformManagementRepository repository)
    : IRequestHandler<GetTenantUsageQuery, Result<TenantUsageResponse>>
{
    public async Task<Result<TenantUsageResponse>> Handle(GetTenantUsageQuery request,
        CancellationToken cancellationToken)
    {
        var usage = await repository.GetUsageAsync(request.TenantId, cancellationToken);
        return usage is null ? Result<TenantUsageResponse>.Failure(new Error("subscription.not_found",
            "Abonelik bulunamadı.", ErrorType.NotFound)) : Result<TenantUsageResponse>.Success(usage);
    }
}

public sealed class GetSupportDiagnosticsQueryHandler(IPlatformManagementRepository repository,
    ITenantContextInitializer tenantInitializer, IClock clock)
    : IRequestHandler<GetSupportDiagnosticsQuery, Result<SupportDiagnosticsResponse>>
{
    public async Task<Result<SupportDiagnosticsResponse>> Handle(GetSupportDiagnosticsQuery request,
        CancellationToken cancellationToken)
    {
        var diagnostics = await repository.GetDiagnosticsAsync(request.TenantId, cancellationToken);
        if (diagnostics is null) return Result<SupportDiagnosticsResponse>.Failure(new Error(
            "tenant.not_found", "İşletme hesabı bulunamadı.", ErrorType.NotFound));
        tenantInitializer.Set(request.TenantId);
        repository.AddAudit(request.TenantId, request.ActorId, "SupportDiagnosticsViewed",
            request.TenantId, clock.UtcNow);
        return Result<SupportDiagnosticsResponse>.Success(diagnostics);
    }
}
