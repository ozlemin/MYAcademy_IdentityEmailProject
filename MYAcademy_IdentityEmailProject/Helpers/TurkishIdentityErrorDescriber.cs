using Microsoft.AspNetCore.Identity;

namespace MYAcademy_IdentityEmailProject.Helpers
{
    public class TurkishIdentityErrorDescriber : IdentityErrorDescriber
    {
        public override IdentityError DuplicateUserName(string userName) =>
            new() { Code = nameof(DuplicateUserName), Description = $"'{userName}' kullanıcı adı zaten kullanılıyor." };

        public override IdentityError DuplicateEmail(string email) =>
            new() { Code = nameof(DuplicateEmail), Description = $"'{email}' e-posta adresi zaten kayıtlı." };

        public override IdentityError InvalidUserName(string? userName) =>
            new() { Code = nameof(InvalidUserName), Description = "Kullanıcı adı yalnızca İngilizce harf, rakam ve (- . _ @ +) karakterlerinden oluşabilir." };

        public override IdentityError InvalidEmail(string? email) =>
            new() { Code = nameof(InvalidEmail), Description = "Geçersiz e-posta adresi." };

        public override IdentityError PasswordTooShort(int length) =>
            new() { Code = nameof(PasswordTooShort), Description = $"Şifreniz en az {length} karakter olmalıdır." };

        public override IdentityError PasswordRequiresDigit() =>
            new() { Code = nameof(PasswordRequiresDigit), Description = "Şifreniz en az bir rakam (0-9) içermelidir." };

        public override IdentityError PasswordRequiresLower() =>
            new() { Code = nameof(PasswordRequiresLower), Description = "Şifreniz en az bir küçük harf (a-z) içermelidir." };

        public override IdentityError PasswordRequiresUpper() =>
            new() { Code = nameof(PasswordRequiresUpper), Description = "Şifreniz en az bir büyük harf (A-Z) içermelidir." };

        public override IdentityError PasswordRequiresNonAlphanumeric() =>
            new() { Code = nameof(PasswordRequiresNonAlphanumeric), Description = "Şifreniz en az bir özel karakter içermelidir." };

        public override IdentityError PasswordMismatch() =>
            new() { Code = nameof(PasswordMismatch), Description = "Mevcut şifreniz hatalı." };

        public override IdentityError InvalidToken() =>
            new() { Code = nameof(InvalidToken), Description = "Doğrulama veya sıfırlama bağlantısı geçersiz ya da süresi dolmuş." };
    }
}
