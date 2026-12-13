using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    [AllowAnonymous]
    public class ErrorPagesController : Controller
    {
        public IActionResult Page401()
        {
            return View("_ErrorPageView", new CustomErrorPageViewModel
            {
                CodeLeft = "4",
                CodeRight = "1",
                IconClass = "bi-shield-lock",
                BadgeText = "Hata 401",
                Title = "Kimlik doğrulama gerekli",
                Description = "Bu sayfayı görüntüleyebilmek için önce Postane hesabınıza giriş yapmanız gerekmektedir."
            });
        }

        public IActionResult Page403()
        {
            return View("_ErrorPageView", new CustomErrorPageViewModel
            {
                CodeLeft = "4",
                CodeRight = "3",
                IconClass = "bi-slash-circle",
                BadgeText = "Hata 403",
                Title = "Bu alana erişim yetkiniz yok",
                Description = "Görüntülemeye çalıştığınız mesaj veya sayfa için gerekli erişim iznine sahip değilsiniz."
            });
        }

        public IActionResult Page404()
        {
            return View("_ErrorPageView", new CustomErrorPageViewModel
            {
                CodeLeft = "4",
                CodeRight = "4",
                IconClass = "bi-envelope-x",
                BadgeText = "Hata 404",
                Title = "Aradığınız sayfa bulunamadı",
                Description = "Bu adres taşınmış, silinmiş ya da hiç var olmamış olabilir. Adresi kontrol edebilir veya aşağıdaki bağlantılarla devam edebilirsiniz."
            });
        }

        public IActionResult Page500()
        {
            return View("_ErrorPageView", new CustomErrorPageViewModel
            {
                CodeLeft = "5",
                CodeRight = "0",
                IconClass = "bi-exclamation-triangle",
                BadgeText = "Hata 500",
                Title = "Sunucu tarafında bir hata oluştu",
                Description = "Beklenmeyen bir teknik aksaklık meydana geldi. Lütfen biraz sonra tekrar deneyin veya gelen kutunuza dönün."
            });
        }
    }
}
