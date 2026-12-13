using MYAcademy_IdentityEmailProject.Entities;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class NavbarUserViewModel
    {
        public string FullName { get; set; } = "Misafir Kullanıcı";
        public string Email { get; set; } = string.Empty;
        public string Initials { get; set; } = "?";
        public string? ImageUrl { get; set; }
    }

    public class SidebarMenuViewModel
    {
        public int UnreadCount { get; set; }
        public int DraftCount { get; set; }
        public int StarredCount { get; set; }
        public int TrashCount { get; set; }
        public int TotalUserMessages { get; set; }
        public string ActiveController { get; set; } = string.Empty;
        public string ActiveAction { get; set; } = string.Empty;
        public int? ActiveCategoryId { get; set; }
        public List<Category> Categories { get; set; } = new();
    }
}
