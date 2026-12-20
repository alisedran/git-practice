using Microsoft.AspNetCore.Identity;

namespace FleetRental.Services;

public sealed class ArabicIdentityErrorDescriber : IdentityErrorDescriber
{
    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };

    public override IdentityError DefaultError() => Error(nameof(DefaultError), "حدث خطأ غير متوقع.");
    public override IdentityError ConcurrencyFailure() => Error(nameof(ConcurrencyFailure), "تغيّرت البيانات؛ أعد المحاولة.");
    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "كلمة المرور غير صحيحة.");
    public override IdentityError InvalidToken() => Error(nameof(InvalidToken), "رمز التحقق غير صالح.");
    public override IdentityError RecoveryCodeRedemptionFailed() => Error(nameof(RecoveryCodeRedemptionFailed), "رمز الاسترداد غير صالح.");
    public override IdentityError LoginAlreadyAssociated() => Error(nameof(LoginAlreadyAssociated), "بيانات الدخول مرتبطة بحساب آخر.");
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), $"اسم المستخدم '{userName}' غير صالح.");
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), $"البريد الإلكتروني '{email}' غير صالح.");
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), $"اسم المستخدم '{userName}' مستخدم مسبقاً.");
    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), $"البريد الإلكتروني '{email}' مستخدم مسبقاً.");
    public override IdentityError InvalidRoleName(string? role) => Error(nameof(InvalidRoleName), $"اسم الدور '{role}' غير صالح.");
    public override IdentityError DuplicateRoleName(string role) => Error(nameof(DuplicateRoleName), $"الدور '{role}' موجود مسبقاً.");
    public override IdentityError UserAlreadyHasPassword() => Error(nameof(UserAlreadyHasPassword), "للمستخدم كلمة مرور بالفعل.");
    public override IdentityError UserLockoutNotEnabled() => Error(nameof(UserLockoutNotEnabled), "إيقاف الحساب غير مفعّل لهذا المستخدم.");
    public override IdentityError UserAlreadyInRole(string role) => Error(nameof(UserAlreadyInRole), $"المستخدم ينتمي بالفعل إلى الدور '{role}'.");
    public override IdentityError UserNotInRole(string role) => Error(nameof(UserNotInRole), $"المستخدم لا ينتمي إلى الدور '{role}'.");
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"يجب ألا تقل كلمة المرور عن {length} أحرف.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(nameof(PasswordRequiresUniqueChars), $"يجب أن تحتوي كلمة المرور على {uniqueChars} أحرف مختلفة على الأقل.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "يجب أن تحتوي كلمة المرور على رمز خاص.");
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "يجب أن تحتوي كلمة المرور على رقم.");
    public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "يجب أن تحتوي كلمة المرور على حرف إنجليزي صغير.");
    public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "يجب أن تحتوي كلمة المرور على حرف إنجليزي كبير.");
}
