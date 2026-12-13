using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Data;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.ViewComponents.MessageLayoutViewComponents
{
    public class _MessageLayoutSidebarComponentPartial : ViewComponent
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly EmailContext _context;

        public _MessageLayoutSidebarComponentPartial(UserManager<AppUser> userManager, EmailContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(HttpContext.User);
            var email = user?.Email ?? string.Empty;

            var controller = ViewContext.RouteData.Values["controller"]?.ToString() ?? string.Empty;
            var action = ViewContext.RouteData.Values["action"]?.ToString() ?? string.Empty;
            int? activeCategoryId = null;
            if (int.TryParse(ViewContext.RouteData.Values["id"]?.ToString(), out var idVal) &&
                string.Equals(action, "ByCategory", StringComparison.OrdinalIgnoreCase))
            {
                activeCategoryId = idVal;
            }

            var model = new SidebarMenuViewModel
            {
                ActiveController = controller,
                ActiveAction = action,
                ActiveCategoryId = activeCategoryId
            };

            if (!string.IsNullOrEmpty(email))
            {
                model.UnreadCount = await _context.Messages.CountAsync(m =>
                    !m.IsDraft && !m.IsDeletedByReceiver && m.ReceiverEmail == email && !m.IsRead);

                model.DraftCount = await _context.Messages.CountAsync(m =>
                    m.IsDraft && !m.IsDeletedBySender && m.SenderEmail == email);

                model.StarredCount = await _context.Messages.CountAsync(m =>
                    !m.IsDraft &&
                    ((m.ReceiverEmail == email && !m.IsDeletedByReceiver && m.IsStarredByReceiver) ||
                     (m.SenderEmail == email && !m.IsDeletedBySender && m.IsStarredBySender)));

                model.TrashCount = await _context.Messages.CountAsync(m =>
                    (!m.IsDraft && m.ReceiverEmail == email && m.IsDeletedByReceiver && !m.IsPurgedByReceiver) ||
                    (m.SenderEmail == email && m.IsDeletedBySender && !m.IsPurgedBySender));

                model.TotalUserMessages = await _context.Messages.CountAsync(m =>
                    (m.ReceiverEmail == email && !m.IsDraft && !m.IsDeletedByReceiver) ||
                    (m.SenderEmail == email && !m.IsDeletedBySender));
            }

            var allCategories = await _context.Categories.ToListAsync();
            model.Categories = DbSeeder.RequiredLabels
                .Select(label => allCategories.FirstOrDefault(c =>
                    string.Equals(c.CategoryName, label, StringComparison.OrdinalIgnoreCase)))
                .Where(c => c != null)
                .Cast<Category>()
                .ToList();

            return View(model);
        }
    }
}
