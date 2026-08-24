using ReviewPlatform.Application.Abstractions.Environment;
using ReviewPlatform.Application.Abstractions.Links;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Features.Tenants.Create;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Tenants.CreateOwnerOnboarding;

public sealed class CreateOwnerOnboardingCommandHandler(ITenantProvisioningRepository repository,
    IUserAccountProvisioner accounts, ITenantContextInitializer tenantInitializer,
    IPublicAppLinkBuilder links, IApplicationEnvironment environment, IClock clock)
    : IRequestHandler<CreateOwnerOnboardingCommand, Result<CreateOwnerOnboardingResponse>>
{
    public async Task<Result<CreateOwnerOnboardingResponse>> Handle(
        CreateOwnerOnboardingCommand request, CancellationToken cancellationToken)
    {
        var owner = await repository.FindOwnerContextAsync(request.TenantId, cancellationToken);
        if (owner is null)
            return Result<CreateOwnerOnboardingResponse>.Failure(new Error("tenant.owner_not_found",
                "Aktif işletme sahibi bulunamadı.", ErrorType.NotFound));
        var email = await accounts.FindEmailAsync(owner.UserId, cancellationToken);
        if (string.IsNullOrWhiteSpace(email))
            return Result<CreateOwnerOnboardingResponse>.Failure(new Error("owner.account_not_found",
                "İşletme sahibi hesabı bulunamadı.", ErrorType.NotFound));

        var token = await accounts.GeneratePasswordResetTokenAsync(owner.UserId, cancellationToken);
        var onboardingUrl = links.PasswordReset(email, token, owner.TenantSlug);
        tenantInitializer.Set(owner.TenantId);
        repository.QueueOwnerOnboarding(owner.TenantId, email, onboardingUrl, clock.UtcNow);
        return Result<CreateOwnerOnboardingResponse>.Success(new(email,
            environment.ExposeOneTimeLinks ? onboardingUrl : null));
    }
}
