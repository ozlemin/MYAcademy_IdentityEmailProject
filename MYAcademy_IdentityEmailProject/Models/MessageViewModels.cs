using System.ComponentModel.DataAnnotations;
using MYAcademy_IdentityEmailProject.Entities;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class MessageListItemViewModel
    {
        public int MessageId { get; set; }
        public string SenderEmail { get; set; } = string.Empty;
        public string ReceiverEmail { get; set; } = string.Empty;
        public string DisplayPersonName { get; set; } = string.Empty;
        public string DisplayPersonEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string MessageDetail { get; set; } = string.Empty;
        public DateTime SendDate { get; set; }
        public bool IsRead { get; set; }
        public bool IsStarred { get; set; }
        public bool IsDraft { get; set; }
        public bool IsIncoming { get; set; }
        public string? CategoryName { get; set; }
        public int? CategoryId { get; set; }
    }

    public class MessageFolderViewModel
    {
        public string FolderKey { get; set; } = "inbox";
        public string Title { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string SearchPlaceholder { get; set; } = "Ara";
        public string? SearchQuery { get; set; }
        public string EmptyIcon { get; set; } = "bi-inbox";
        public string EmptyText { get; set; } = "Bu klasörde henüz mesaj yok.";
        public bool ShowUnreadFilter { get; set; } = true;
        public bool ShowBulkReadButtons { get; set; } = true;
        public bool ShowStarButton { get; set; } = true;
        public bool IsSendbox { get; set; }
        public bool IsTrashFolder { get; set; }
        public bool IsDraftFolder { get; set; }
        public int? CategoryId { get; set; }
        public int TotalCount => Messages.Count;
        public int UnreadCount => Messages.Count(m => !m.IsRead);
        public int StarredCount => Messages.Count(m => m.IsStarred);
        public List<MessageListItemViewModel> Messages { get; set; } = new();
    }

    public class MessageDetailViewModel
    {
        public int MessageId { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string SenderEmail { get; set; } = string.Empty;
        public string SenderInitials { get; set; } = "?";
        public string? SenderImageUrl { get; set; }
        public string ReceiverName { get; set; } = string.Empty;
        public string ReceiverEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string MessageDetail { get; set; } = string.Empty;
        public DateTime SendDate { get; set; }
        public bool IsRead { get; set; }
        public bool IsStarred { get; set; }
        public bool IsDraft { get; set; }
        public bool IsDeleted { get; set; }
        public bool IsSender { get; set; }
        public bool IsReceiver { get; set; }
        public int? CurrentCategoryId { get; set; }
        public string? CurrentCategoryName { get; set; }
        public List<Category> AvailableCategories { get; set; } = new();
    }

    public class CreateMessageViewModel
    {
        public int? MessageId { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir alıcı e-posta adresi giriniz.")]
        public string? ReceiverEmail { get; set; }

        [Required(ErrorMessage = "Konu alanı zorunludur.")]
        [StringLength(200, ErrorMessage = "Konu en fazla 200 karakter olabilir.")]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mesaj içeriği zorunludur.")]
        public string MessageDetail { get; set; } = string.Empty;

        public int? CategoryId { get; set; }
        public string ActionType { get; set; } = "send";
        public List<Category> AvailableCategories { get; set; } = new();
        public List<(string Email, string FullName)> SuggestedRecipients { get; set; } = new();
    }
}
