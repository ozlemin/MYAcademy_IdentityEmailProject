using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;
using MYAcademy_IdentityEmailProject.Services;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    [AllowAnonymous]
    public class RegisterController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailService _emailService;

        public RegisterController(UserManager<AppUser> userManager, IEmailService emailService)
        {
            _userManager = userManager;
            _emailService = emailService;
        }

        [HttpGet]
        public IActionResult SignUp()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Inbox", "Message");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignUp(UserRegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            int validationCode = RandomNumberGenerator.GetInt32(100000, 1000000);
            var appUser = new AppUser
            {
                Name = model.Name.Trim(),
                Surname = model.Surname.Trim(),
                Email = model.Email.Trim(),
                UserName = model.Username.Trim(),
                ValidCode = validationCode,
                ValidCodeExpireTime = DateTime.UtcNow.AddMinutes(3)
            };

            var result = await _userManager.CreateAsync(appUser, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }

            try
            {
                await _emailService.SendEmailAsync(
                    appUser.Email,
                    $"{appUser.Name} {appUser.Surname}",
                    "Postane - E-posta Doğrulama Kodu",
                    $"Merhaba {appUser.Name},\n\nHesabınızı doğrulamak için 6 haneli kodunuz: {validationCode}\nBu kod 3 dakika geçerlidir.");
                TempData["SuccessMessage"] = "Doğrulama kodu e-posta adresinize gönderildi.";
            }
            catch (Exception ex)
            {
                TempData["WarningMessage"] = $"Hesabınız oluşturuldu ancak doğrulama e-postası gönderilemedi: {ex.Message}";
            }

            return RedirectToAction("ConfirmEmail", new { email = appUser.Email });
        }

        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return RedirectToAction("SignIn", "Login");
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                TempData["ErrorMessage"] = "Kullanıcı bulunamadı.";
                return RedirectToAction("SignIn", "Login");
            }

            if (user.EmailConfirmed)
            {
                TempData["SuccessMessage"] = "E-posta adresiniz zaten doğrulanmış. Giriş yapabilirsiniz.";
                return RedirectToAction("SignIn", "Login");
            }

            var model = new ConfirmEmailViewModel
            {
                Email = user.Email!,
                ExpireTimeUtc = user.ValidCodeExpireTime
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmEmail(ConfirmEmailViewModel model)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Bu e-posta adresine ait kullanıcı bulunamadı.");
                return View(model);
            }

            model.ExpireTimeUtc = user.ValidCodeExpireTime;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (user.ValidCode == null || user.ValidCodeExpireTime == null)
            {
                ModelState.AddModelError(string.Empty, "Aktif bir doğrulama kodu bulunamadı. Lütfen yeni kod isteyin.");
                return View(model);
            }

            if (DateTime.UtcNow > user.ValidCodeExpireTime.Value)
            {
                ModelState.AddModelError(string.Empty, "Doğrulama kodunun süresi dolmuş. Lütfen yeni kod gönderin.");
                return View(model);
            }

            if (user.ValidCode != model.Code)
            {
                ModelState.AddModelError(nameof(model.Code), "Girdiğiniz 6 haneli doğrulama kodu hatalı.");
                return View(model);
            }

            user.EmailConfirmed = true;
            user.ValidCode = null;
            user.ValidCodeExpireTime = null;
            await _userManager.UpdateAsync(user);

            TempData["SuccessMessage"] = "E-posta adresiniz başarıyla doğrulandı! Şimdi giriş yapabilirsiniz.";
            return RedirectToAction("SignIn", "Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendCode(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                return RedirectToAction("SignIn", "Login");
            }

            if (user.EmailConfirmed)
            {
                TempData["SuccessMessage"] = "E-posta adresiniz zaten doğrulanmış.";
                return RedirectToAction("SignIn", "Login");
            }

            int newCode = RandomNumberGenerator.GetInt32(100000, 1000000);
            user.ValidCode = newCode;
            user.ValidCodeExpireTime = DateTime.UtcNow.AddMinutes(3);
            await _userManager.UpdateAsync(user);

            try
            {
                await _emailService.SendEmailAsync(
                    user.Email!,
                    $"{user.Name} {user.Surname}",
                    "Postane - Yeni Doğrulama Kodunuz",
                    $"Merhaba {user.Name},\n\nYeni 6 haneli doğrulama kodunuz: {newCode}\nBu kod 3 dakika geçerlidir.");
                TempData["SuccessMessage"] = "Yeni doğrulama kodu e-posta adresinize gönderildi.";
            }
            catch (Exception ex)
            {
                TempData["WarningMessage"] = $"Yeni kod üretildi ancak e-posta gönderilemedi: {ex.Message}";
            }

            return RedirectToAction("ConfirmEmail", new { email = user.Email });
        }
    }
}
