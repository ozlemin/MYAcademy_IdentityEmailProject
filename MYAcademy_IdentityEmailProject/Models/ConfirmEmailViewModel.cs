using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class ConfirmEmailViewModel
    {
        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "6 haneli doğrulama kodunu giriniz.")]
        [Range(100000, 999999, ErrorMessage = "Doğrulama kodu 6 haneli olmalıdır.")]
        public int? Code { get; set; }

        public DateTime? ExpireTimeUtc { get; set; }
    }
}
