namespace MYAcademy_IdentityEmailProject.Models
{
    public class DashboardViewModel
    {
        public string UserFullName { get; set; } = string.Empty;
        public int InboxCount { get; set; }
        public int SendboxCount { get; set; }
        public int UnreadCount { get; set; }
        public int StarredCount { get; set; }
        public int DraftCount { get; set; }
        public int TrashCount { get; set; }

        public List<string> DayLabels { get; set; } = new();
        public List<int> IncomingCounts { get; set; } = new();
        public List<int> OutgoingCounts { get; set; } = new();
        public List<MessageListItemViewModel> RecentMessages { get; set; } = new();
    }

    public class CustomErrorPageViewModel
    {
        public string CodeLeft { get; set; } = "4";
        public string CodeRight { get; set; } = "4";
        public string IconClass { get; set; } = "bi-envelope-x";
        public string BadgeText { get; set; } = "Hata 404";
        public string Title { get; set; } = "Aradığınız sayfa bulunamadı";
        public string Description { get; set; } = string.Empty;
    }
}
