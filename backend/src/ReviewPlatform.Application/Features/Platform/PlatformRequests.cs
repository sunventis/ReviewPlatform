using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Subscriptions;

namespace ReviewPlatform.Application.Features.Platform;

public sealed record BootstrapAdminCommand(string SuppliedKey, string Email, string DisplayName,
    string Password) : ICommand<Result<BootstrapAdminResponse>>, ITransactionalCommand;
public sealed record ListPlatformTenantsQuery : IQuery<IReadOnlyList<PlatformTenantDto>>;
public sealed record SetTenantActiveCommand(Guid TenantId, bool IsActive, Guid ActorId)
    : ICommand<Result<bool>>, ITransactionalCommand;
public sealed record UpdateTenantSubscriptionCommand(Guid TenantId, PlanCode Plan,
    SubscriptionStatus Status, int MaxUsers, int MaxLocations, int MaxTouchpoints,
    int MonthlyFeedbackLimit, DateTimeOffset PeriodStartUtc, DateTimeOffset PeriodEndUtc,
    Guid ActorId) : ICommand<Result<bool>>, ITransactionalCommand;
public sealed record GetTenantUsageQuery(Guid TenantId) : IQuery<Result<TenantUsageResponse>>;
public sealed record GetSupportDiagnosticsQuery(Guid TenantId, Guid ActorId)
    : IQuery<Result<SupportDiagnosticsResponse>>, ITransactionalCommand;

public sealed class BootstrapAdminValidator : IRequestValidator<BootstrapAdminCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(BootstrapAdminCommand request) =>
        !System.Net.Mail.MailAddress.TryCreate(request.Email, out _) ||
        string.IsNullOrWhiteSpace(request.DisplayName) || string.IsNullOrWhiteSpace(request.Password)
            ? new Dictionary<string, string[]>
                { ["request"] = ["Geçerli e-posta, görünen ad ve parola zorunludur."] }
            : new Dictionary<string, string[]>();
}

public sealed class UpdateTenantSubscriptionValidator
    : IRequestValidator<UpdateTenantSubscriptionCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(UpdateTenantSubscriptionCommand request) =>
        !Enum.IsDefined(request.Plan) || !Enum.IsDefined(request.Status) ||
        request.PeriodEndUtc <= request.PeriodStartUtc
            ? new Dictionary<string, string[]>
                { ["subscription"] = ["Abonelik bilgileri geçersizdir."] }
            : new Dictionary<string, string[]>();
}
