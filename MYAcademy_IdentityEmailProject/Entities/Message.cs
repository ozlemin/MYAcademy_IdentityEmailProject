namespace MYAcademy_IdentityEmailProject.Entities
{
    public class Message
    {
        public int MessageId { get; set; }
        public string ReceiverEmail { get; set; } = string.Empty;
        public string SenderEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public DateTime SendDate { get; set; }
        public string MessageDetail { get; set; } = string.Empty;
        public bool IsRead { get; set; }

        // Taslak, yıldız ve kullanıcı bazlı soft-delete alanları
        public bool IsDraft { get; set; }
        public bool IsStarredBySender { get; set; }
        public bool IsStarredByReceiver { get; set; }
        public bool IsDeletedBySender { get; set; }
        public bool IsDeletedByReceiver { get; set; }
        public bool IsPurgedBySender { get; set; }
        public bool IsPurgedByReceiver { get; set; }

        // Varsayılan kategori ve kullanıcıya özel etiket alanları
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        public int? SenderCategoryId { get; set; }
        public Category? SenderCategory { get; set; }

        public int? ReceiverCategoryId { get; set; }
        public Category? ReceiverCategory { get; set; }
    }
}
