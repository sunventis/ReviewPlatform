using System.Net.Mail;
using ReviewPlatform.Application.Abstractions.Links;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Authorization;

namespace ReviewPlatform.Application.Features.Authentication;

public sealed class LoginCommandHandler(IAuthenticationIdentityGateway identity,
    IAuthenticationRepository repository) : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    public async Task<Result<LoginResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await identity.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null || !user.IsActive ||
            !await identity.CheckPasswordAsync(user.Id, request.Password, cancellationToken))
            return InvalidCredentials();

        if (string.IsNullOrWhiteSpace(request.TenantSlug))
        {
            if (!await identity.IsPlatformAdminAsync(user.Id, cancellationToken))
                return Result<LoginResponse>.Failure(new Error("tenant.slug_required",
                    "İşletme kodu zorunludur.", ErrorType.Validation));
            await identity.SignInPlatformAsync(user.Id, request.RememberMe, cancellationToken);
            return Result<LoginResponse>.Success(new(user.Id, user.Email, user.DisplayName,
                PlatformRoles.PlatformAdmin));
        }

        var tenant = await repository.FindTenantAsync(request.TenantSlug.Trim().ToLowerInvariant(),
            cancellationToken);
        if (tenant is null) return InvalidCredentials();
        if (!tenant.SubscriptionActive)
            return Result<LoginResponse>.Failure(new Error("tenant.subscription_inactive",
                "İşletme aboneliği aktif değil.", ErrorType.Forbidden));
        var membership = await repository.FindMembershipAsync(tenant.Id, user.Id, cancellationToken);
        if (membership is null) return InvalidCredentials();
        await identity.SignInTenantAsync(user.Id, tenant.Id, membership.Role, request.RememberMe,
            cancellationToken);
        return Result<LoginResponse>.Success(new(user.Id, user.Email, user.DisplayName,
            membership.Role.ToString(), new(tenant.Id, tenant.Name, tenant.Slug)));
    }

    private static Result<LoginResponse> InvalidCredentials() => Result<LoginResponse>.Failure(
        new Error("auth.invalid_credentials", "E-posta, parola veya işletme kodu hatalıdır.", ErrorType.Unauthorized));
}

public sealed class LogoutCommandHandler(IAuthenticationIdentityGateway identity)
    : IRequestHandler<LogoutCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(LogoutCommand request, CancellationToken cancellationToken)
    { await identity.SignOutAsync(cancellationToken); return Result<bool>.Success(true); }
}

public sealed class ForgotPasswordCommandHandler(IAuthenticationIdentityGateway identity,
    IAuthenticationRepository repository, ITenantContextInitializer tenantInitializer,
    IPublicAppLinkBuilder links, IClock clock)
    : IRequestHandler<ForgotPasswordCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        if (!MailAddress.TryCreate(request.Email, out _) || string.IsNullOrWhiteSpace(request.TenantSlug))
            return Result<bool>.Success(true);
        var tenant = await repository.FindTenantAsync(request.TenantSlug.Trim().ToLowerInvariant(), cancellationToken);
        var user = await identity.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (tenant is null || user is null || !user.IsActive ||
            await repository.FindMembershipAsync(tenant.Id, user.Id, cancellationToken) is null)
            return Result<bool>.Success(true);
        tenantInitializer.Set(tenant.Id);
        var token = await identity.GeneratePasswordResetTokenAsync(user.Id, cancellationToken);
        var url = links.PasswordReset(user.Email, token, tenant.Slug);
        repository.QueueEmail(tenant.Id, user.Email, "Şifre sıfırlama",
            $"Şifrenizi sıfırlamak için bağlantıyı kullanın: {url}", clock.UtcNow);
        return Result<bool>.Success(true);
    }
}

public sealed class ResetPasswordCommandHandler(IAuthenticationIdentityGateway identity)
    : IRequestHandler<ResetPasswordCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await identity.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null) return InvalidLink();
        var result = await identity.ResetPasswordAsync(user.Id, request.Token, request.NewPassword, cancellationToken);
        return result.Succeeded ? Result<bool>.Success(true) : Result<bool>.Failure(new Error(
            "password.reset_failed", "Parola sıfırlanamadı.", ErrorType.Validation, result.Errors));
    }
    private static Result<bool> InvalidLink() => Result<bool>.Failure(new Error("password.link_invalid",
        "Şifre sıfırlama bağlantısı geçersiz veya süresi dolmuş.", ErrorType.Validation));
}

public sealed class RequestEmailConfirmationCommandHandler(IAuthenticationIdentityGateway identity,
    IAuthenticationRepository repository, ITenantContextInitializer tenantInitializer,
    IPublicAppLinkBuilder links, IClock clock)
    : IRequestHandler<RequestEmailConfirmationCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(RequestEmailConfirmationCommand request,
        CancellationToken cancellationToken)
    {
        if (!MailAddress.TryCreate(request.Email, out _) || string.IsNullOrWhiteSpace(request.TenantSlug))
            return Result<bool>.Success(true);
        var tenant = await repository.FindTenantAsync(request.TenantSlug.Trim().ToLowerInvariant(), cancellationToken);
        var user = await identity.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (tenant is null || user is null || user.EmailConfirmed) return Result<bool>.Success(true);
        if (await repository.FindMembershipAsync(tenant.Id, user.Id, cancellationToken) is null)
            return Result<bool>.Success(true);
        tenantInitializer.Set(tenant.Id);
        var token = await identity.GenerateEmailConfirmationTokenAsync(user.Id, cancellationToken);
        var url = links.EmailConfirmation(user.Email, token, tenant.Slug);
        repository.QueueEmail(tenant.Id, user.Email, "E-posta adresinizi doğrulayın",
            $"E-posta adresinizi doğrulamak için bağlantıyı kullanın: {url}", clock.UtcNow);
        return Result<bool>.Success(true);
    }
}

public sealed class ConfirmEmailCommandHandler(IAuthenticationIdentityGateway identity)
    : IRequestHandler<ConfirmEmailCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await identity.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null) return Invalid();
        var result = await identity.ConfirmEmailAsync(user.Id, request.Token, cancellationToken);
        return result.Succeeded ? Result<bool>.Success(true) : Result<bool>.Failure(new Error(
            "email.confirmation_failed", "Doğrulama bağlantısı geçersiz veya süresi dolmuş.",
            ErrorType.Validation, result.Errors));
    }
    private static Result<bool> Invalid() => Result<bool>.Failure(new Error("email.link_invalid",
        "Doğrulama bağlantısı geçersiz veya süresi dolmuş.", ErrorType.Validation));
}
