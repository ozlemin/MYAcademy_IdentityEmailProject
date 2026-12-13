using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public DashboardController(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user?.Email == null) return RedirectToAction("SignIn", "Login");

            var email = user.Email;
            var tr = new CultureInfo("tr-TR");
            var today = DateTime.Today;
            var startDate = today.AddDays(-6);

            var inboxCount = await _context.Messages.CountAsync(m =>
                m.ReceiverEmail == email && !m.IsDraft && !m.IsDeletedByReceiver && !m.IsPurgedByReceiver);

            var sendboxCount = await _context.Messages.CountAsync(m =>
                m.SenderEmail == email && !m.IsDraft && !m.IsDeletedBySender && !m.IsPurgedBySender);

            var unreadCount = await _context.Messages.CountAsync(m =>
                m.ReceiverEmail == email && !m.IsDraft && !m.IsDeletedByReceiver && !m.IsPurgedByReceiver && !m.IsRead);

            var starredCount = await _context.Messages.CountAsync(m =>
                !m.IsDraft &&
                ((m.ReceiverEmail == email && !m.IsDeletedByReceiver && !m.IsPurgedByReceiver && m.IsStarredByReceiver) ||
                 (m.SenderEmail == email && !m.IsDeletedBySender && !m.IsPurgedBySender && m.IsStarredBySender)));

            var draftCount = await _context.Messages.CountAsync(m =>
                m.SenderEmail == email && m.IsDraft && !m.IsDeletedBySender && !m.IsPurgedBySender);

            var trashCount = await _context.Messages.CountAsync(m =>
                (!m.IsDraft && m.ReceiverEmail == email && m.IsDeletedByReceiver && !m.IsPurgedByReceiver) ||
                (m.SenderEmail == email && m.IsDeletedBySender && !m.IsPurgedBySender));

            var weekMessages = await _context.Messages
                .Where(m => !m.IsDraft && m.SendDate >= startDate &&
                    ((m.ReceiverEmail == email && !m.IsDeletedByReceiver && !m.IsPurgedByReceiver) ||
                     (m.SenderEmail == email && !m.IsDeletedBySender && !m.IsPurgedBySender)))
                .Select(m => new { m.SendDate, m.ReceiverEmail, m.SenderEmail, m.IsDeletedByReceiver, m.IsDeletedBySender })
                .ToListAsync();

            var dayLabels = new List<string>();
            var incomingCounts = new List<int>();
            var outgoingCounts = new List<int>();

            for (int i = 0; i < 7; i++)
            {
                var date = startDate.AddDays(i);
                dayLabels.Add(date.ToString("dd MMM", tr));
                incomingCounts.Add(weekMessages.Count(m =>
                    m.SendDate.Date == date &&
                    string.Equals(m.ReceiverEmail, email, StringComparison.OrdinalIgnoreCase) &&
                    !m.IsDeletedByReceiver));
                outgoingCounts.Add(weekMessages.Count(m =>
                    m.SendDate.Date == date &&
                    string.Equals(m.SenderEmail, email, StringComparison.OrdinalIgnoreCase) &&
                    !m.IsDeletedBySender));
            }

            var recentRaw = await _context.Messages
                .Include(m => m.ReceiverCategory)
                .Include(m => m.Category)
                .Where(m => m.ReceiverEmail == email && !m.IsDraft && !m.IsDeletedByReceiver && !m.IsPurgedByReceiver)
                .OrderByDescending(m => m.SendDate)
                .Take(5)
                .ToListAsync();

            var senderEmails = recentRaw.Select(r => r.SenderEmail).Distinct().ToList();
            var users = await _userManager.Users
                .Where(u => u.Email != null && senderEmails.Contains(u.Email))
                .ToDictionaryAsync(u => u.Email!, u => $"{u.Name} {u.Surname}".Trim(), StringComparer.OrdinalIgnoreCase);

            var recentMessages = recentRaw.Select(m => new MessageListItemViewModel
            {
                MessageId = m.MessageId,
                SenderEmail = m.SenderEmail,
                DisplayPersonName = users.TryGetValue(m.SenderEmail, out var name) && !string.IsNullOrWhiteSpace(name) ? name : m.SenderEmail,
                DisplayPersonEmail = m.SenderEmail,
                Subject = m.Subject,
                MessageDetail = m.MessageDetail,
                SendDate = m.SendDate,
                IsRead = m.IsRead,
                CategoryName = (m.ReceiverCategory ?? m.Category)?.CategoryName
            }).ToList();

            var model = new DashboardViewModel
            {
                UserFullName = $"{user.Name} {user.Surname}".Trim(),
                InboxCount = inboxCount,
                SendboxCount = sendboxCount,
                UnreadCount = unreadCount,
                StarredCount = starredCount,
                DraftCount = draftCount,
                TrashCount = trashCount,
                DayLabels = dayLabels,
                IncomingCounts = incomingCounts,
                OutgoingCounts = outgoingCounts,
                RecentMessages = recentMessages
            };

            return View(model);
        }
    }
}
