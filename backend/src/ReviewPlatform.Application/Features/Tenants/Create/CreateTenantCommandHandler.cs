using ReviewPlatform.Application.Abstractions.Environment;
using ReviewPlatform.Application.Abstractions.Links;
using ReviewPlatform.Application.Abstractions.Security;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Memberships;
using ReviewPlatform.Domain.Subscriptions;
using ReviewPlatform.Domain.Tenants;

namespace ReviewPlatform.Application.Features.Tenants.Create;

public sealed class CreateTenantCommandHandler(ITenantProvisioningRepository repository,
    IUserAccountProvisioner accounts, ITenantContextInitializer tenantInitializer,
    ISecureTokenService tokens, IPublicAppLinkBuilder links, IApplicationEnvironment environment,
    IClock clock) : IRequestHandler<CreateTenantCommand, Result<CreateTenantResponse>>
{
    public async Task<Result<CreateTenantResponse>> Handle(CreateTenantCommand request,
        CancellationToken cancellationToken)
    {
        var slug = request.Slug.Trim().ToLowerInvariant();
        var ownerEmail = request.OwnerEmail.Trim().ToLowerInvariant();
        if (await repository.SlugExistsAsync(slug, cancellationToken))
            return Result<CreateTenantResponse>.Failure(new Error("tenant.slug_conflict",
                "Bu işletme kodu zaten kullanılıyor.", ErrorType.Conflict));
        if (await accounts.EmailExistsAsync(ownerEmail, cancellationToken))
            return Result<CreateTenantResponse>.Failure(new Error("owner.email_conflict",
                "İşletme sahibinin e-posta adresi zaten kayıtlı.", ErrorType.Conflict));

        var now = clock.UtcNow;
        var tenant = new Tenant(Guid.NewGuid(), request.Name.Trim(), slug, now);
        repository.AddTenant(tenant);
        repository.AddSubscription(new TenantSubscription(Guid.NewGuid(), tenant.Id, PlanCode.Starter,
            SubscriptionStatus.Trialing, 5, 3, 50, 1000, now, now.AddDays(14), now));

        var bootstrapPassword = $"{tokens.Generate()}aA1!";
        var account = await accounts.CreateAsync(ownerEmail, request.OwnerDisplayName.Trim(),
            bootstrapPassword, now, cancellationToken);
        if (!account.Succeeded)
            return Result<CreateTenantResponse>.Failure(new Error("owner.creation_failed",
                "İşletme sahibi hesabı oluşturulamadı.", ErrorType.Validation, account.Errors));

        tenantInitializer.Set(tenant.Id);
        repository.AddMembership(new TenantMembership(Guid.NewGuid(), tenant.Id, account.UserId!.Value,
            TenantRole.TenantOwner, allLocations: true, now));
        var resetToken = await accounts.GeneratePasswordResetTokenAsync(account.UserId.Value,
            cancellationToken);
        var onboardingUrl = links.PasswordReset(ownerEmail, resetToken, tenant.Slug);
        repository.QueueOwnerOnboarding(tenant.Id, ownerEmail, onboardingUrl, now);

        return Result<CreateTenantResponse>.Success(new CreateTenantResponse(tenant.Id, tenant.Name,
            tenant.Slug, account.UserId.Value, ownerEmail,
            environment.ExposeOneTimeLinks ? onboardingUrl : null));
    }
}
