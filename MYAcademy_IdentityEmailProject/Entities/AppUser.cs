using Microsoft.AspNetCore.Identity;

namespace MYAcademy_IdentityEmailProject.Entities
{
    public class AppUser : IdentityUser
    {
        public string Name { get; set; } = string.Empty;
        public string Surname { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? Description { get; set; }
        public int? ValidCode { get; set; }
        public DateTime? ValidCodeExpireTime { get; set; }
    }
}
