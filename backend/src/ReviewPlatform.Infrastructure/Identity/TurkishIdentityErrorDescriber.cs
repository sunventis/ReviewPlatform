using Microsoft.AspNetCore.Identity;

namespace ReviewPlatform.Infrastructure.Identity;

internal sealed class TurkishIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() => Error(nameof(DefaultError), "İşlem tamamlanamadı.");
    public override IdentityError ConcurrencyFailure() => Error(nameof(ConcurrencyFailure),
        "Kayıt başka bir işlem tarafından değiştirildi. Lütfen yeniden deneyin.");
    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "Mevcut parola hatalıdır.");
    public override IdentityError InvalidToken() => Error(nameof(InvalidToken), "Güvenlik kodu geçersiz veya süresi dolmuş.");
    public override IdentityError LoginAlreadyAssociated() => Error(nameof(LoginAlreadyAssociated),
        "Bu harici giriş başka bir hesapla ilişkilendirilmiş.");
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName),
        $"'{userName}' kullanıcı adı geçersizdir.");
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail),
        $"'{email}' e-posta adresi geçersizdir.");
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName),
        $"'{userName}' kullanıcı adı zaten kullanılıyor.");
    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail),
        $"'{email}' e-posta adresi zaten kullanılıyor.");
    public override IdentityError InvalidRoleName(string? role) => Error(nameof(InvalidRoleName),
        $"'{role}' rolü geçersizdir.");
    public override IdentityError DuplicateRoleName(string role) => Error(nameof(DuplicateRoleName),
        $"'{role}' rolü zaten mevcut.");
    public override IdentityError UserAlreadyHasPassword() => Error(nameof(UserAlreadyHasPassword),
        "Kullanıcının zaten bir parolası var.");
    public override IdentityError UserLockoutNotEnabled() => Error(nameof(UserLockoutNotEnabled),
        "Bu kullanıcı için hesap kilitleme etkin değil.");
    public override IdentityError UserAlreadyInRole(string role) => Error(nameof(UserAlreadyInRole),
        $"Kullanıcı zaten '{role}' rolünde.");
    public override IdentityError UserNotInRole(string role) => Error(nameof(UserNotInRole),
        $"Kullanıcı '{role}' rolünde değil.");
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort),
        $"Parola en az {length} karakter olmalıdır.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric),
        "Parola en az bir özel karakter içermelidir.");
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit),
        "Parola en az bir rakam içermelidir.");
    public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower),
        "Parola en az bir küçük harf içermelidir.");
    public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper),
        "Parola en az bir büyük harf içermelidir.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(nameof(PasswordRequiresUniqueChars),
        $"Parola en az {uniqueChars} farklı karakter içermelidir.");
    public override IdentityError RecoveryCodeRedemptionFailed() => Error(nameof(RecoveryCodeRedemptionFailed),
        "Kurtarma kodu kullanılamadı.");

    private static IdentityError Error(string code, string description) => new()
    {
        Code = code,
        Description = description
    };
}
