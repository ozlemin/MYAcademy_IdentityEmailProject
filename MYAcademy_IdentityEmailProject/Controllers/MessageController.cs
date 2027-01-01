using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Data;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    [Authorize]
    public class MessageController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public MessageController(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<AppUser?> GetCurrentUserAsync() =>
            await _userManager.GetUserAsync(User);

        private async Task<List<Category>> GetRequiredCategoriesAsync()
        {
            var allCategories = await _context.Categories.ToListAsync();
            return DbSeeder.RequiredLabels
                .Select(label => allCategories.FirstOrDefault(c =>
                    string.Equals(c.CategoryName, label, StringComparison.OrdinalIgnoreCase)))
                .Where(c => c != null)
                .Cast<Category>()
                .ToList();
        }

        private static string FormatFallbackName(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return "Bilinmeyen";
            var tr = new CultureInfo("tr-TR");
            var local = email.Split('@')[0].Replace('.', ' ').Replace('_', ' ').Replace('-', ' ');
            return tr.TextInfo.ToTitleCase(local.ToLower(tr));
        }

        private async Task<Dictionary<string, AppUser>> LoadUsersByEmailsAsync(IEnumerable<string> emails)
        {
            var distinct = emails
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var users = await _userManager.Users
                .Where(u => u.Email != null && distinct.Contains(u.Email))
                .ToListAsync();

            var map = new Dictionary<string, AppUser>(StringComparer.OrdinalIgnoreCase);
            foreach (var u in users)
            {
                if (!string.IsNullOrWhiteSpace(u.Email) && !map.ContainsKey(u.Email))
                {
                    map[u.Email] = u;
                }
            }
            return map;
        }

        private async Task<List<MessageListItemViewModel>> BuildListViewModelsAsync(
            List<Message> messages,
            string currentEmail,
            bool preferSenderAsCounterparty)
        {
            var emails = messages.SelectMany(m => new[] { m.SenderEmail, m.ReceiverEmail });
            var userMap = await LoadUsersByEmailsAsync(emails);

            return messages.Select(m =>
            {
                var isSender = string.Equals(m.SenderEmail, currentEmail, StringComparison.OrdinalIgnoreCase);
                var isReceiver = string.Equals(m.ReceiverEmail, currentEmail, StringComparison.OrdinalIgnoreCase);

                var counterpartyEmail = preferSenderAsCounterparty ? m.SenderEmail : m.ReceiverEmail;
                if (!preferSenderAsCounterparty && !isSender) counterpartyEmail = m.SenderEmail;
                if (preferSenderAsCounterparty && !isReceiver) counterpartyEmail = m.ReceiverEmail;

                var displayName = userMap.TryGetValue(counterpartyEmail, out var counterpartyUser)
                    ? $"{counterpartyUser.Name} {counterpartyUser.Surname}".Trim()
                    : FormatFallbackName(counterpartyEmail);

                if (string.IsNullOrWhiteSpace(displayName))
                    displayName = FormatFallbackName(counterpartyEmail);

                var isStarred = (isReceiver && m.IsStarredByReceiver) || (isSender && m.IsStarredBySender);
                var category = isReceiver && !preferSenderAsCounterparty ? m.SenderCategory :
                               isReceiver ? (m.ReceiverCategory ?? m.Category) :
                               (m.SenderCategory ?? m.Category);

                if (!isReceiver && isSender)
                {
                    category = m.SenderCategory ?? m.Category;
                }
                else if (isReceiver && !isSender)
                {
                    category = m.ReceiverCategory ?? m.Category;
                }

                return new MessageListItemViewModel
                {
                    MessageId = m.MessageId,
                    SenderEmail = m.SenderEmail,
                    ReceiverEmail = m.ReceiverEmail,
                    DisplayPersonName = string.IsNullOrWhiteSpace(counterpartyEmail) ? "(Alıcı Belirtilmedi)" : displayName,
                    DisplayPersonEmail = counterpartyEmail,
                    Subject = string.IsNullOrWhiteSpace(m.Subject) ? "(Konu Yok)" : m.Subject,
                    MessageDetail = m.MessageDetail,
                    SendDate = m.SendDate,
                    IsRead = m.IsRead,
                    IsStarred = isStarred,
                    IsDraft = m.IsDraft,
                    IsIncoming = isReceiver && preferSenderAsCounterparty,
                    CategoryId = category?.CategoryId,
                    CategoryName = category?.CategoryName
                };
            }).ToList();
        }

        private static List<MessageListItemViewModel> ApplySearchFilter(List<MessageListItemViewModel> items, string? q)
        {
            if (string.IsNullOrWhiteSpace(q)) return items;
            var term = q.Trim();
            return items.Where(m =>
                m.DisplayPersonName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                m.DisplayPersonEmail.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                m.Subject.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                m.MessageDetail.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        public async Task<IActionResult> Inbox(string? q)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return RedirectToAction("SignIn", "Login");

            var messages = await _context.Messages
                .Include(m => m.Category)
                .Include(m => m.ReceiverCategory)
                .Include(m => m.SenderCategory)
                .Where(m => m.ReceiverEmail == user.Email && !m.IsDraft && !m.IsDeletedByReceiver && !m.IsPurgedByReceiver)
                .OrderByDescending(m => m.SendDate)
                .ToListAsync();

            var items = ApplySearchFilter(await BuildListViewModelsAsync(messages, user.Email, preferSenderAsCounterparty: true), q);

            var model = new MessageFolderViewModel
            {
                FolderKey = "inbox",
                Title = "Gelen Kutusu",
                Subtitle = "Gelen mesajlarınızı görüntüleyin ve yönetin.",
                SearchPlaceholder = "Gönderen, konu veya içerikte ara",
                SearchQuery = q,
                EmptyIcon = "bi-inbox",
                EmptyText = "Gelen kutunuzda henüz mesaj yok.",
                ShowUnreadFilter = true,
                ShowBulkReadButtons = true,
                ShowStarButton = true,
                Messages = items
            };
            return View(model);
        }

        public async Task<IActionResult> Sendbox(string? q)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return RedirectToAction("SignIn", "Login");

            var messages = await _context.Messages
                .Include(m => m.Category)
                .Include(m => m.ReceiverCategory)
                .Include(m => m.SenderCategory)
                .Where(m => m.SenderEmail == user.Email && !m.IsDraft && !m.IsDeletedBySender && !m.IsPurgedBySender)
                .OrderByDescending(m => m.SendDate)
                .ToListAsync();

            var items = ApplySearchFilter(await BuildListViewModelsAsync(messages, user.Email, preferSenderAsCounterparty: false), q);

            var model = new MessageFolderViewModel
            {
                FolderKey = "sendbox",
                Title = "Gönderilenler",
                Subtitle = "Gönderdiğiniz mesajları görüntüleyin ve yönetin.",
                SearchPlaceholder = "Alıcı, konu veya içerikte ara",
                SearchQuery = q,
                EmptyIcon = "bi-send",
                EmptyText = "Henüz gönderilmiş bir mesajınız yok.",
                ShowUnreadFilter = true,
                ShowBulkReadButtons = false,
                ShowStarButton = true,
                IsSendbox = true,
                Messages = items
            };
            return View(model);
        }

        public async Task<IActionResult> Drafts(string? q)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return RedirectToAction("SignIn", "Login");

            var messages = await _context.Messages
                .Include(m => m.Category)
                .Include(m => m.SenderCategory)
                .Where(m => m.SenderEmail == user.Email && m.IsDraft && !m.IsDeletedBySender && !m.IsPurgedBySender)
                .OrderByDescending(m => m.SendDate)
                .ToListAsync();

            var items = ApplySearchFilter(await BuildListViewModelsAsync(messages, user.Email, preferSenderAsCounterparty: false), q);

            var model = new MessageFolderViewModel
            {
                FolderKey = "drafts",
                Title = "Taslaklar",
                Subtitle = "Henüz göndermediğiniz taslak mesajlarınızı düzenleyin veya gönderin.",
                SearchPlaceholder = "Taslaklarda ara",
                SearchQuery = q,
                EmptyIcon = "bi-file-earmark-text",
                EmptyText = "Kayıtlı taslak mesajınız yok.",
                ShowUnreadFilter = false,
                ShowBulkReadButtons = false,
                ShowStarButton = false,
                IsDraftFolder = true,
                Messages = items
            };
            return View("FolderList", model);
        }

        public async Task<IActionResult> Starred(string? q)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return RedirectToAction("SignIn", "Login");

            var messages = await _context.Messages
                .Include(m => m.Category)
                .Include(m => m.ReceiverCategory)
                .Include(m => m.SenderCategory)
                .Where(m => !m.IsDraft &&
                    ((m.ReceiverEmail == user.Email && !m.IsDeletedByReceiver && !m.IsPurgedByReceiver && m.IsStarredByReceiver) ||
                     (m.SenderEmail == user.Email && !m.IsDeletedBySender && !m.IsPurgedBySender && m.IsStarredBySender)))
                .OrderByDescending(m => m.SendDate)
                .ToListAsync();

            var items = ApplySearchFilter(await BuildListViewModelsAsync(messages, user.Email, preferSenderAsCounterparty: true), q);

            var model = new MessageFolderViewModel
            {
                FolderKey = "starred",
                Title = "Yıldızlı Mesajlar",
                Subtitle = "Önemli olarak işaretlediğiniz mesajlar.",
                SearchPlaceholder = "Yıldızlı mesajlarda ara",
                SearchQuery = q,
                EmptyIcon = "bi-star",
                EmptyText = "Henüz yıldızladığınız bir mesaj yok.",
                ShowUnreadFilter = true,
                ShowBulkReadButtons = false,
                ShowStarButton = true,
                Messages = items
            };
            return View("FolderList", model);
        }

        public async Task<IActionResult> Trash(string? q)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return RedirectToAction("SignIn", "Login");

            var messages = await _context.Messages
                .Include(m => m.Category)
                .Include(m => m.ReceiverCategory)
                .Include(m => m.SenderCategory)
                .Where(m =>
                    (!m.IsDraft && m.ReceiverEmail == user.Email && m.IsDeletedByReceiver && !m.IsPurgedByReceiver) ||
                    (m.SenderEmail == user.Email && m.IsDeletedBySender && !m.IsPurgedBySender))
                .OrderByDescending(m => m.SendDate)
                .ToListAsync();

            var items = ApplySearchFilter(await BuildListViewModelsAsync(messages, user.Email, preferSenderAsCounterparty: true), q);

            var model = new MessageFolderViewModel
            {
                FolderKey = "trash",
                Title = "Çöp Kutusu",
                Subtitle = "Silinen mesajları geri yükleyebilir veya kalıcı olarak silebilirsiniz.",
                SearchPlaceholder = "Çöp kutusunda ara",
                SearchQuery = q,
                EmptyIcon = "bi-trash3",
                EmptyText = "Çöp kutunuz boş.",
                ShowUnreadFilter = false,
                ShowBulkReadButtons = false,
                ShowStarButton = false,
                IsTrashFolder = true,
                Messages = items
            };
            return View("FolderList", model);
        }

        public async Task<IActionResult> ByCategory(int id, string? q)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return RedirectToAction("SignIn", "Login");

            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            var messages = await _context.Messages
                .Include(m => m.Category)
                .Include(m => m.ReceiverCategory)
                .Include(m => m.SenderCategory)
                .Where(m => !m.IsDraft &&
                    ((m.ReceiverEmail == user.Email && !m.IsDeletedByReceiver && !m.IsPurgedByReceiver && (m.ReceiverCategoryId ?? m.CategoryId) == id) ||
                     (m.SenderEmail == user.Email && !m.IsDeletedBySender && !m.IsPurgedBySender && (m.SenderCategoryId ?? m.CategoryId) == id)))
                .OrderByDescending(m => m.SendDate)
                .ToListAsync();

            var items = ApplySearchFilter(await BuildListViewModelsAsync(messages, user.Email, preferSenderAsCounterparty: true), q);

            var model = new MessageFolderViewModel
            {
                FolderKey = "category",
                CategoryId = id,
                Title = $"{category.CategoryName} Etiketi",
                Subtitle = $"'{category.CategoryName}' etiketi atanmış mesajlarınız.",
                SearchPlaceholder = "Etiket içinde ara",
                SearchQuery = q,
                EmptyIcon = "bi-tag",
                EmptyText = $"'{category.CategoryName}' etiketine sahip mesaj bulunamadı.",
                ShowUnreadFilter = true,
                ShowBulkReadButtons = false,
                ShowStarButton = true,
                Messages = items
            };
            return View("FolderList", model);
        }

        private async Task<List<(string Email, string FullName)>> GetSuggestedRecipientsAsync(string currentEmail)
        {
            var users = await _userManager.Users
                .Where(u => u.Email != null && u.Email != currentEmail)
                .OrderBy(u => u.Name)
                .Select(u => new { u.Email, u.Name, u.Surname })
                .ToListAsync();

            return users
                .Select(u => (u.Email!, $"{u.Name} {u.Surname}".Trim()))
                .ToList();
        }

        [HttpGet]
        public async Task<IActionResult> CreateMessage(int? draftId, int? replyToId, int? forwardId)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return RedirectToAction("SignIn", "Login");

            var categories = await GetRequiredCategoriesAsync();
            var model = new CreateMessageViewModel
            {
                CategoryId = categories.FirstOrDefault()?.CategoryId,
                AvailableCategories = categories,
                SuggestedRecipients = await GetSuggestedRecipientsAsync(user.Email)
            };

            if (draftId.HasValue)
            {
                var draft = await _context.Messages.FirstOrDefaultAsync(m =>
                    m.MessageId == draftId.Value && m.SenderEmail == user.Email && m.IsDraft && !m.IsDeletedBySender);
                if (draft == null) return NotFound();

                model.MessageId = draft.MessageId;
                model.ReceiverEmail = draft.ReceiverEmail;
                model.Subject = draft.Subject;
                model.MessageDetail = draft.MessageDetail;
                model.CategoryId = draft.SenderCategoryId ?? draft.CategoryId;
            }
            else if (replyToId.HasValue)
            {
                var original = await _context.Messages.FirstOrDefaultAsync(m =>
                    m.MessageId == replyToId.Value && (m.ReceiverEmail == user.Email || m.SenderEmail == user.Email));
                if (original != null)
                {
                    model.ReceiverEmail = string.Equals(original.SenderEmail, user.Email, StringComparison.OrdinalIgnoreCase)
                        ? original.ReceiverEmail
                        : original.SenderEmail;
                    model.Subject = original.Subject.StartsWith("Re:", StringComparison.OrdinalIgnoreCase)
                        ? original.Subject
                        : $"Re: {original.Subject}";
                    model.MessageDetail = $"\n\n--- Önceki Mesaj ({original.SendDate:dd.MM.yyyy HH:mm}) ---\n{original.MessageDetail}";
                }
            }
            else if (forwardId.HasValue)
            {
                var original = await _context.Messages.FirstOrDefaultAsync(m =>
                    m.MessageId == forwardId.Value && (m.ReceiverEmail == user.Email || m.SenderEmail == user.Email));
                if (original != null)
                {
                    model.Subject = original.Subject.StartsWith("Fwd:", StringComparison.OrdinalIgnoreCase)
                        ? original.Subject
                        : $"Fwd: {original.Subject}";
                    model.MessageDetail = $"\n\n--- İletilen Mesaj ---\nGönderen: {original.SenderEmail}\nTarih: {original.SendDate:dd.MM.yyyy HH:mm}\nKonu: {original.Subject}\n\n{original.MessageDetail}";
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMessage(CreateMessageViewModel model)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return RedirectToAction("SignIn", "Login");

            model.AvailableCategories = await GetRequiredCategoriesAsync();
            model.SuggestedRecipients = await GetSuggestedRecipientsAsync(user.Email);
            var isDraft = string.Equals(model.ActionType, "draft", StringComparison.OrdinalIgnoreCase);

            if (!isDraft && string.IsNullOrWhiteSpace(model.ReceiverEmail))
            {
                ModelState.AddModelError(nameof(model.ReceiverEmail), "Gönderim için alıcı e-posta adresi zorunludur.");
            }

            AppUser? receiverUser = null;
            if (!isDraft && !string.IsNullOrWhiteSpace(model.ReceiverEmail))
            {
                receiverUser = await _userManager.FindByEmailAsync(model.ReceiverEmail.Trim());
                if (receiverUser == null)
                {
                    ModelState.AddModelError(nameof(model.ReceiverEmail), "Sistemde bu e-posta adresine kayıtlı bir kullanıcı bulunamadı.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var defaultCategoryId = model.CategoryId
                ?? model.AvailableCategories.FirstOrDefault()?.CategoryId
                ?? await _context.Categories.Select(c => c.CategoryId).FirstAsync();

            Message message;
            if (model.MessageId.HasValue)
            {
                var existingDraft = await _context.Messages.FirstOrDefaultAsync(m =>
                    m.MessageId == model.MessageId.Value && m.SenderEmail == user.Email && m.IsDraft);
                if (existingDraft == null) return NotFound();
                message = existingDraft;
            }
            else
            {
                message = new Message();
                _context.Messages.Add(message);
            }

            message.SenderEmail = user.Email;
            message.ReceiverEmail = receiverUser?.Email ?? model.ReceiverEmail?.Trim() ?? string.Empty;
            message.Subject = model.Subject.Trim();
            message.MessageDetail = model.MessageDetail.Trim();
            message.SendDate = DateTime.Now;
            message.IsRead = false;
            message.IsDraft = isDraft;
            message.CategoryId = defaultCategoryId;
            message.SenderCategoryId = defaultCategoryId;
            message.ReceiverCategoryId = defaultCategoryId;

            await _context.SaveChangesAsync();

            if (isDraft)
            {
                TempData["SuccessMessage"] = "Mesaj taslaklara kaydedildi.";
                return RedirectToAction("Drafts");
            }

            TempData["SuccessMessage"] = "Mesajınız başarıyla gönderildi.";
            return RedirectToAction("Sendbox");
        }

        [HttpGet]
        public async Task<IActionResult> MessageDetail(int id)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return RedirectToAction("SignIn", "Login");

            var message = await _context.Messages
                .Include(m => m.Category)
                .Include(m => m.SenderCategory)
                .Include(m => m.ReceiverCategory)
                .FirstOrDefaultAsync(m => m.MessageId == id);

            if (message == null) return NotFound();

            var isSender = string.Equals(message.SenderEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            var isReceiver = string.Equals(message.ReceiverEmail, user.Email, StringComparison.OrdinalIgnoreCase);

            if (!isSender && !isReceiver)
            {
                return RedirectToAction("Page403", "ErrorPages");
            }

            if (message.IsDraft && isSender)
            {
                return RedirectToAction("CreateMessage", new { draftId = message.MessageId });
            }

            if (isReceiver && !message.IsRead)
            {
                message.IsRead = true;
                await _context.SaveChangesAsync();
            }

            var userMap = await LoadUsersByEmailsAsync(new[] { message.SenderEmail, message.ReceiverEmail });
            var senderUser = userMap.GetValueOrDefault(message.SenderEmail);
            var receiverUser = userMap.GetValueOrDefault(message.ReceiverEmail);

            var senderName = senderUser != null ? $"{senderUser.Name} {senderUser.Surname}".Trim() : FormatFallbackName(message.SenderEmail);
            var receiverName = receiverUser != null ? $"{receiverUser.Name} {receiverUser.Surname}".Trim() : FormatFallbackName(message.ReceiverEmail);

            var tr = new CultureInfo("tr-TR");
            var initials = string.Concat(senderName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => p[0])).ToUpper(tr);
            if (string.IsNullOrEmpty(initials)) initials = "?";

            var currentCategory = isReceiver ? (message.ReceiverCategory ?? message.Category) : (message.SenderCategory ?? message.Category);

            var model = new MessageDetailViewModel
            {
                MessageId = message.MessageId,
                SenderName = senderName,
                SenderEmail = message.SenderEmail,
                SenderInitials = initials,
                SenderImageUrl = senderUser?.ImageUrl,
                ReceiverName = receiverName,
                ReceiverEmail = message.ReceiverEmail,
                Subject = message.Subject,
                MessageDetail = message.MessageDetail,
                SendDate = message.SendDate,
                IsRead = message.IsRead,
                IsStarred = (isReceiver && message.IsStarredByReceiver) || (isSender && message.IsStarredBySender),
                IsDraft = message.IsDraft,
                IsDeleted = (isReceiver && message.IsDeletedByReceiver) || (isSender && message.IsDeletedBySender),
                IsSender = isSender,
                IsReceiver = isReceiver,
                CurrentCategoryId = currentCategory?.CategoryId,
                CurrentCategoryName = currentCategory?.CategoryName,
                AvailableCategories = await GetRequiredCategoriesAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStar(int id, string? returnUrl)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return Unauthorized();

            var message = await _context.Messages.FindAsync(id);
            if (message == null) return NotFound();

            var isSender = string.Equals(message.SenderEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            var isReceiver = string.Equals(message.ReceiverEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            if (!isSender && !isReceiver) return Forbid();

            bool newState = false;
            if (isReceiver)
            {
                message.IsStarredByReceiver = !message.IsStarredByReceiver;
                newState = message.IsStarredByReceiver;
            }
            if (isSender)
            {
                message.IsStarredBySender = !message.IsStarredBySender;
                newState = message.IsStarredBySender;
            }

            await _context.SaveChangesAsync();

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true, isStarred = newState });
            }

            return Redirect(string.IsNullOrEmpty(returnUrl) ? Url.Action("MessageDetail", new { id })! : returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleRead(int id)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return Unauthorized();

            var message = await _context.Messages.FindAsync(id);
            if (message == null) return NotFound();

            if (!string.Equals(message.ReceiverEmail, user.Email, StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            message.IsRead = !message.IsRead;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = message.IsRead ? "Mesaj okundu olarak işaretlendi." : "Mesaj okunmadı olarak işaretlendi.";
            return message.IsRead
                ? RedirectToAction("MessageDetail", new { id })
                : RedirectToAction("Inbox");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignCategory(int id, int categoryId)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return Unauthorized();

            var message = await _context.Messages.FindAsync(id);
            if (message == null) return NotFound();

            var isSender = string.Equals(message.SenderEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            var isReceiver = string.Equals(message.ReceiverEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            if (!isSender && !isReceiver) return Forbid();

            var categoryExists = await _context.Categories.AnyAsync(c => c.CategoryId == categoryId);
            if (!categoryExists) return BadRequest();

            if (isReceiver) message.ReceiverCategoryId = categoryId;
            if (isSender) message.SenderCategoryId = categoryId;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Etiket güncellendi.";
            return RedirectToAction("MessageDetail", new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdateRead([FromForm] List<int> ids, [FromForm] bool isRead)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return Unauthorized();

            if (ids == null || ids.Count == 0) return Json(new { success = false });

            var messages = await _context.Messages
                .Where(m => ids.Contains(m.MessageId) && m.ReceiverEmail == user.Email)
                .ToListAsync();

            foreach (var msg in messages)
            {
                msg.IsRead = isRead;
            }
            await _context.SaveChangesAsync();

            return Json(new { success = true, count = messages.Count });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveToTrash(int id, string? returnAction)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return Unauthorized();

            var message = await _context.Messages.FindAsync(id);
            if (message == null) return NotFound();

            var isSender = string.Equals(message.SenderEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            var isReceiver = string.Equals(message.ReceiverEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            if (!isSender && !isReceiver) return Forbid();

            if (isReceiver) message.IsDeletedByReceiver = true;
            if (isSender) message.IsDeletedBySender = true;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Mesaj Çöp Kutusu'na taşındı.";
            return RedirectToAction(string.IsNullOrWhiteSpace(returnAction) ? "Inbox" : returnAction);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkMoveToTrash([FromForm] List<int> ids)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return Unauthorized();

            if (ids == null || ids.Count == 0) return Json(new { success = false });

            var messages = await _context.Messages
                .Where(m => ids.Contains(m.MessageId) && (m.ReceiverEmail == user.Email || m.SenderEmail == user.Email))
                .ToListAsync();

            foreach (var msg in messages)
            {
                if (string.Equals(msg.ReceiverEmail, user.Email, StringComparison.OrdinalIgnoreCase))
                    msg.IsDeletedByReceiver = true;
                if (string.Equals(msg.SenderEmail, user.Email, StringComparison.OrdinalIgnoreCase))
                    msg.IsDeletedBySender = true;
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true, count = messages.Count });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreFromTrash(int id)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return Unauthorized();

            var message = await _context.Messages.FindAsync(id);
            if (message == null) return NotFound();

            var isSender = string.Equals(message.SenderEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            var isReceiver = string.Equals(message.ReceiverEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            if (!isSender && !isReceiver) return Forbid();

            if (isReceiver) message.IsDeletedByReceiver = false;
            if (isSender) message.IsDeletedBySender = false;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Mesaj geri yüklendi.";
            return RedirectToAction("Trash");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HardDelete(int id)
        {
            var user = await GetCurrentUserAsync();
            if (user?.Email == null) return Unauthorized();

            var message = await _context.Messages.FindAsync(id);
            if (message == null) return NotFound();

            var isSender = string.Equals(message.SenderEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            var isReceiver = string.Equals(message.ReceiverEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            if (!isSender && !isReceiver) return Forbid();

            if (isReceiver)
            {
                message.IsDeletedByReceiver = true;
                message.IsPurgedByReceiver = true;
            }
            if (isSender)
            {
                message.IsDeletedBySender = true;
                message.IsPurgedBySender = true;
            }

            // Her iki taraf da kalıcı sildiyse veya taslaksa kaydı veritabanından tamamen temizle
            if (message.IsDraft || (message.IsPurgedBySender && message.IsPurgedByReceiver))
            {
                _context.Messages.Remove(message);
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Mesaj kalıcı olarak silindi.";
            return RedirectToAction(message.IsDraft ? "Drafts" : "Trash");
        }
    }
}
