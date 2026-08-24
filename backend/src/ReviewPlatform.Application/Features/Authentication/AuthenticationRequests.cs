using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Authentication;

public sealed record LoginCommand(string Email, string Password, string? TenantSlug, bool RememberMe)
    : ICommand<Result<LoginResponse>>;
public sealed record LogoutCommand : ICommand<Result<bool>>;
public sealed record ForgotPasswordCommand(string Email, string TenantSlug)
    : ICommand<Result<bool>>, ITransactionalCommand;
public sealed record ResetPasswordCommand(string Email, string Token, string NewPassword)
    : ICommand<Result<bool>>;
public sealed record RequestEmailConfirmationCommand(string Email, string TenantSlug)
    : ICommand<Result<bool>>, ITransactionalCommand;
public sealed record ConfirmEmailCommand(string Email, string Token) : ICommand<Result<bool>>;

public sealed class LoginCommandValidator : IRequestValidator<LoginCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(LoginCommand request) =>
        !System.Net.Mail.MailAddress.TryCreate(request.Email, out _) || string.IsNullOrWhiteSpace(request.Password)
            ? new Dictionary<string, string[]> { ["credentials"] = ["E-posta ve parola zorunludur."] }
            : new Dictionary<string, string[]>();
}

public sealed class ResetPasswordCommandValidator : IRequestValidator<ResetPasswordCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(ResetPasswordCommand request) =>
        !System.Net.Mail.MailAddress.TryCreate(request.Email, out _) ||
        string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NewPassword)
            ? new Dictionary<string, string[]> { ["request"] = ["İstek geçersizdir."] }
            : new Dictionary<string, string[]>();
}

public sealed class ConfirmEmailCommandValidator : IRequestValidator<ConfirmEmailCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(ConfirmEmailCommand request) =>
        !System.Net.Mail.MailAddress.TryCreate(request.Email, out _) || string.IsNullOrWhiteSpace(request.Token)
            ? new Dictionary<string, string[]> { ["request"] = ["Doğrulama bağlantısı geçersiz veya süresi dolmuş."] }
            : new Dictionary<string, string[]>();
}
