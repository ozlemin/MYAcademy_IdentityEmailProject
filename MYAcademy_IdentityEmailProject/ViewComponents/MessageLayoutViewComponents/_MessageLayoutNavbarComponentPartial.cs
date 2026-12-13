using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.ViewComponents.MessageLayoutViewComponents
{
    public class _MessageLayoutNavbarComponentPartial : ViewComponent
    {
        private readonly UserManager<AppUser> _userManager;

        public _MessageLayoutNavbarComponentPartial(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null)
            {
                return View(new NavbarUserViewModel());
            }

            var tr = new CultureInfo("tr-TR");
            var fullName = $"{user.Name} {user.Surname}".Trim();
            var initials = string.Empty;
            if (!string.IsNullOrWhiteSpace(user.Name))
                initials += user.Name[0].ToString().ToUpper(tr);
            if (!string.IsNullOrWhiteSpace(user.Surname))
                initials += user.Surname[0].ToString().ToUpper(tr);

            var model = new NavbarUserViewModel
            {
                FullName = string.IsNullOrWhiteSpace(fullName) ? user.UserName ?? "Kullanıcı" : fullName,
                Email = user.Email ?? string.Empty,
                Initials = string.IsNullOrWhiteSpace(initials) ? "?" : initials,
                ImageUrl = user.ImageUrl
            };

            return View(model);
        }
    }
}
