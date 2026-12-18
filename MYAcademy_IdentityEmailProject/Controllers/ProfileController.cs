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
    public class ProfileController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IWebHostEnvironment _environment;
        private readonly EmailContext _context;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        public ProfileController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IWebHostEnvironment environment,
            EmailContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _environment = environment;
            _context = context;
        }

        private static string ComputeInitials(string? name, string? surname, string? username)
        {
            var tr = new CultureInfo("tr-TR");
            var initials = string.Empty;
            if (!string.IsNullOrWhiteSpace(name))
                initials += name.Trim()[0].ToString().ToUpper(tr);
            if (!string.IsNullOrWhiteSpace(surname))
                initials += surname.Trim()[0].ToString().ToUpper(tr);

            if (string.IsNullOrWhiteSpace(initials) && !string.IsNullOrWhiteSpace(username))
                initials = username.Trim()[0].ToString().ToUpper(tr);

            return string.IsNullOrWhiteSpace(initials) ? "?" : initials;
        }

        private async Task<ProfileIndexViewModel> BuildModelAsync(AppUser user)
        {
            var email = user.Email ?? string.Empty;

            var inboxCount = await _context.Messages.CountAsync(m =>
                m.ReceiverEmail == email && !m.IsDraft && !m.IsDeletedByReceiver && !m.IsPurgedByReceiver);

            var sendboxCount = await _context.Messages.CountAsync(m =>
                m.SenderEmail == email && !m.IsDraft && !m.IsDeletedBySender && !m.IsPurgedBySender);

            var starredCount = await _context.Messages.CountAsync(m =>
                !m.IsDraft &&
                ((m.ReceiverEmail == email && !m.IsDeletedByReceiver && !m.IsPurgedByReceiver && m.IsStarredByReceiver) ||
                 (m.SenderEmail == email && !m.IsDeletedBySender && !m.IsPurgedBySender && m.IsStarredBySender)));

            return new ProfileIndexViewModel
            {
                Username = user.UserName ?? string.Empty,
                Email = email,
                EmailConfirmed = user.EmailConfirmed,
                ImageUrl = user.ImageUrl,
                Initials = ComputeInitials(user.Name, user.Surname, user.UserName),
                Name = user.Name,
                Surname = user.Surname,
                PhoneNumber = user.PhoneNumber,
                Description = user.Description,
                InboxCount = inboxCount,
                SendboxCount = sendboxCount,
                StarredCount = starredCount
            };
        }

        private void DeleteLocalProfileImage(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl) || !imageUrl.StartsWith("/images/profiles/", StringComparison.OrdinalIgnoreCase))
                return;

            var relative = imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(_environment.WebRootPath, relative);
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("SignIn", "Login");

            return View(await BuildModelAsync(user));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(ProfileIndexViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("SignIn", "Login");

            foreach (var key in ModelState.Keys.Where(k => k.StartsWith("PasswordModel", StringComparison.OrdinalIgnoreCase)).ToList())
            {
                ModelState.Remove(key);
            }

            if (model.ProfileImage != null && model.ProfileImage.Length > 0)
            {
                var ext = Path.GetExtension(model.ProfileImage.FileName).ToLowerInvariant();
                if (!AllowedExtensions.Contains(ext))
                {
                    ModelState.AddModelError(nameof(model.ProfileImage), "Sadece .jpg, .jpeg, .png veya .webp dosyaları yükleyebilirsiniz.");
                }
                else if (model.ProfileImage.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError(nameof(model.ProfileImage), "Profil fotoğrafı en fazla 2 MB olabilir.");
                }
            }

            if (!ModelState.IsValid)
            {
                var baseModel = await BuildModelAsync(user);
                model.Username = baseModel.Username;
                model.Email = baseModel.Email;
                model.EmailConfirmed = baseModel.EmailConfirmed;
                model.ImageUrl = baseModel.ImageUrl;
                model.Initials = baseModel.Initials;
                model.InboxCount = baseModel.InboxCount;
                model.SendboxCount = baseModel.SendboxCount;
                model.StarredCount = baseModel.StarredCount;
                return View("Index", model);
            }

            if (model.ProfileImage != null && model.ProfileImage.Length > 0)
            {
                var uploadDir = Path.Combine(_environment.WebRootPath, "images", "profiles");
                Directory.CreateDirectory(uploadDir);

                var ext = Path.GetExtension(model.ProfileImage.FileName).ToLowerInvariant();
                var fileName = $"{Guid.NewGuid():N}{ext}";
                var filePath = Path.Combine(uploadDir, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ProfileImage.CopyToAsync(stream);
                }

                DeleteLocalProfileImage(user.ImageUrl);
                user.ImageUrl = $"/images/profiles/{fileName}";
            }

            user.Name = model.Name.Trim();
            user.Surname = model.Surname.Trim();
            user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();
            user.Description = model.Description?.Trim();

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Profil bilgileriniz güncellendi.";
                return RedirectToAction("Index");
            }

            foreach (var err in result.Errors)
            {
                ModelState.AddModelError(string.Empty, err.Description);
            }

            var fallbackModel = await BuildModelAsync(user);
            model.Username = fallbackModel.Username;
            model.Email = fallbackModel.Email;
            model.EmailConfirmed = fallbackModel.EmailConfirmed;
            model.ImageUrl = fallbackModel.ImageUrl;
            model.Initials = fallbackModel.Initials;
            model.InboxCount = fallbackModel.InboxCount;
            model.SendboxCount = fallbackModel.SendboxCount;
            model.StarredCount = fallbackModel.StarredCount;
            return View("Index", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveProfileImage()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("SignIn", "Login");

            DeleteLocalProfileImage(user.ImageUrl);
            user.ImageUrl = null;
            await _userManager.UpdateAsync(user);

            TempData["SuccessMessage"] = "Profil fotoğrafı kaldırıldı.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword([Bind(Prefix = "PasswordModel")] ChangePasswordViewModel passwordModel)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("SignIn", "Login");

            if (!ModelState.IsValid)
            {
                var fullModel = await BuildModelAsync(user);
                fullModel.PasswordModel = passwordModel;
                return View("Index", fullModel);
            }

            var result = await _userManager.ChangePasswordAsync(user, passwordModel.CurrentPassword, passwordModel.NewPassword);
            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                TempData["SuccessMessage"] = "Şifreniz başarıyla değiştirildi.";
                return RedirectToAction("Index");
            }

            var viewModel = await BuildModelAsync(user);
            foreach (var err in result.Errors)
            {
                ModelState.AddModelError(string.Empty, err.Description);
            }
            return View("Index", viewModel);
        }
    }
}
