using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        public ProfileController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _environment = environment;
        }

        private async Task<ProfileIndexViewModel?> BuildModelAsync(AppUser user) =>
            new ProfileIndexViewModel
            {
                Username = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                ImageUrl = user.ImageUrl,
                Name = user.Name,
                Surname = user.Surname,
                Description = user.Description
            };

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

            // Şifre formu bu aksiyona gönderilmediği için PasswordModel validasyonunu hariç tut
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
                model.Username = user.UserName ?? string.Empty;
                model.Email = user.Email ?? string.Empty;
                model.ImageUrl = user.ImageUrl;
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

                user.ImageUrl = $"/images/profiles/{fileName}";
            }

            user.Name = model.Name.Trim();
            user.Surname = model.Surname.Trim();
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
            model.Username = user.UserName ?? string.Empty;
            model.Email = user.Email ?? string.Empty;
            model.ImageUrl = user.ImageUrl;
            return View("Index", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword([Bind(Prefix = "PasswordModel")] ChangePasswordViewModel passwordModel)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("SignIn", "Login");

            if (!ModelState.IsValid)
            {
                var fullModel = (await BuildModelAsync(user))!;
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

            var viewModel = (await BuildModelAsync(user))!;
            foreach (var err in result.Errors)
            {
                ModelState.AddModelError(string.Empty, err.Description);
            }
            return View("Index", viewModel);
        }
    }
}
