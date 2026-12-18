using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;

namespace MYAcademy_IdentityEmailProject.Data
{
    public static class DbSeeder
    {
        public static readonly string[] RequiredLabels =
        {
            "İş",
            "Kişisel",
            "Önemli",
            "Eğitim",
            "Finans",
            "Diğer"
        };

        public static async Task SeedCategoriesAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<EmailContext>();
            await context.Database.MigrateAsync();

            var existingNames = await context.Categories
                .Select(c => c.CategoryName)
                .ToListAsync();

            foreach (var label in RequiredLabels)
            {
                if (!existingNames.Any(n => string.Equals(n, label, StringComparison.OrdinalIgnoreCase)))
                {
                    context.Categories.Add(new Category { CategoryName = label });
                }
            }

            await context.SaveChangesAsync();
            await SeedDemoMessagesAsync(scope.ServiceProvider, context);
        }

        private static async Task SeedDemoMessagesAsync(IServiceProvider scopedServices, EmailContext context)
        {
            var userManager = scopedServices.GetRequiredService<UserManager<AppUser>>();

            var demoColleagues = new[]
            {
                new { Name = "Ayşe", Surname = "Demir", Email = "ayse.demir@postane.com", UserName = "aysedemir", Desc = "Ürün Yönetimi Lideri" },
                new { Name = "Mehmet", Surname = "Kaya", Email = "mehmet.kaya@postane.com", UserName = "mehmetkaya", Desc = "Finans & Muhasebe" },
                new { Name = "Zeynep", Surname = "Arslan", Email = "zeynep.arslan@postane.com", UserName = "zeyneparslan", Desc = "İnsan Kaynakları" },
                new { Name = "Can", Surname = "Öztürk", Email = "can.ozturk@postane.com", UserName = "canozturk", Desc = "Yazılım Mimarisi" },
                new { Name = "Selin", Surname = "Yıldız", Email = "selin.yildiz@postane.com", UserName = "selinyildiz", Desc = "Eğitim & Akademi" }
            };

            foreach (var item in demoColleagues)
            {
                if (await userManager.FindByEmailAsync(item.Email) == null)
                {
                    var colleague = new AppUser
                    {
                        Name = item.Name,
                        Surname = item.Surname,
                        Email = item.Email,
                        UserName = item.UserName,
                        Description = item.Desc,
                        EmailConfirmed = true
                    };
                    await userManager.CreateAsync(colleague, "Postane123");
                }
            }

            var previewUser = await userManager.FindByEmailAsync("umut@gmail.com")
                              ?? await userManager.Users.FirstOrDefaultAsync();
            if (previewUser?.Email == null) return;

            var targetEmail = previewUser.Email;
            var hasIncoming = await context.Messages.AnyAsync(m => m.ReceiverEmail == targetEmail);
            if (hasIncoming) return;

            var categories = await context.Categories.ToListAsync();
            int GetCatId(string name) =>
                categories.FirstOrDefault(c => string.Equals(c.CategoryName, name, StringComparison.OrdinalIgnoreCase))?.CategoryId
                ?? categories.First().CategoryId;

            var catIs = GetCatId("İş");
            var catKisisel = GetCatId("Kişisel");
            var catOnemli = GetCatId("Önemli");
            var catEgitim = GetCatId("Eğitim");
            var catFinans = GetCatId("Finans");
            var catDiger = GetCatId("Diğer");

            var now = DateTime.Now;

            var demoMessages = new List<Message>
            {
                // Gelen Kutusu (Okunmamış + Yıldızlı)
                new()
                {
                    SenderEmail = "ayse.demir@postane.com",
                    ReceiverEmail = targetEmail,
                    Subject = "Q4 Sprint Planlama Toplantısı ve Yol Haritası",
                    MessageDetail = "Merhaba,\n\nYarın saat 10:30'da yeni dönem ürün yol haritasını netleştirmek için toplantı yapacağız. Katılım öncesi son sunum dosyasını gözden geçirmeni rica ederim.\n\nİyi çalışmalar,\nAyşe Demir",
                    SendDate = now.AddMinutes(-35),
                    IsRead = false,
                    IsStarredByReceiver = true,
                    CategoryId = catOnemli,
                    SenderCategoryId = catIs,
                    ReceiverCategoryId = catOnemli
                },
                new()
                {
                    SenderEmail = "mehmet.kaya@postane.com",
                    ReceiverEmail = targetEmail,
                    Subject = "Aralık Ayı Fatura ve Bütçe Onayı Hakkında",
                    MessageDetail = "Selamlar,\n\nBulut altyapı ve lisans yenileme faturaları muhasebe sistemine işlendi. Onay listenizi bugün gün sonuna kadar kontrol edebilirseniz ödemeleri sıraya alacağız.\n\nTeşekkürler,\nMehmet Kaya",
                    SendDate = now.AddHours(-3),
                    IsRead = false,
                    IsStarredByReceiver = false,
                    CategoryId = catFinans,
                    SenderCategoryId = catFinans,
                    ReceiverCategoryId = catFinans
                },
                new()
                {
                    SenderEmail = "can.ozturk@postane.com",
                    ReceiverEmail = targetEmail,
                    Subject = "ASP.NET Core Identity Güvenlik Güncellemesi",
                    MessageDetail = "Merhaba,\n\nCanlı ortama çıkmadan önce e-posta doğrulama süre sınırı ve Lockout politikalarını tekrar test ettik. PR üzerinde son onayını bekliyorum.\n\nKolay gelsin,\nCan Öztürk",
                    SendDate = now.AddDays(-1).AddHours(-2),
                    IsRead = false,
                    IsStarredByReceiver = true,
                    CategoryId = catIs,
                    SenderCategoryId = catIs,
                    ReceiverCategoryId = catIs
                },
                // Gelen Kutusu (Okunmuş)
                new()
                {
                    SenderEmail = "selin.yildiz@postane.com",
                    ReceiverEmail = targetEmail,
                    Subject = "Bootcamp Proje Değerlendirme Takvimi Açıklandı",
                    MessageDetail = "Merhaba,\n\n12. Dönem proje sunum takvimi ve teknik değerlendirme kriterleri paylaşıldı. Dashboard ve MailKit entegrasyonu bölümlerini örnek akışla birlikte sunmanız bekleniyor.\n\nBaşarılar,\nSelin Yıldız",
                    SendDate = now.AddDays(-2),
                    IsRead = true,
                    IsStarredByReceiver = true,
                    CategoryId = catEgitim,
                    SenderCategoryId = catEgitim,
                    ReceiverCategoryId = catEgitim
                },
                new()
                {
                    SenderEmail = "zeynep.arslan@postane.com",
                    ReceiverEmail = targetEmail,
                    Subject = "Yeni Yıl Ekip Yemeği ve Etkinlik Anketi",
                    MessageDetail = "Herkese merhaba!\n\nBu ay sonu düzenleyeceğimiz ekip buluşması için mekan ve tarih anketini doldurmayı unutmayın. Önerilerinizi yanıt olarak iletebilirsiniz.\n\nSevgiler,\nZeynep",
                    SendDate = now.AddDays(-3),
                    IsRead = true,
                    IsStarredByReceiver = false,
                    CategoryId = catKisisel,
                    SenderCategoryId = catKisisel,
                    ReceiverCategoryId = catKisisel
                },
                new()
                {
                    SenderEmail = "ayse.demir@postane.com",
                    ReceiverEmail = targetEmail,
                    Subject = "Müşteri Geri Bildirim Raporu (Özet)",
                    MessageDetail = "Merhaba,\n\nSon kullanıcı anketinde yeni koyu tema ve arama hızı konusunda çok olumlu yorumlar aldık. Detaylı istatistikleri bir sonraki değerlendirmede paylaşacağım.",
                    SendDate = now.AddDays(-4),
                    IsRead = true,
                    IsStarredByReceiver = false,
                    CategoryId = catIs,
                    SenderCategoryId = catIs,
                    ReceiverCategoryId = catIs
                },
                new()
                {
                    SenderEmail = "zeynep.arslan@postane.com",
                    ReceiverEmail = targetEmail,
                    Subject = "Ofis Kartı ve Park Yeri Bilgilendirmesi",
                    MessageDetail = "Merhaba,\n\nYeni bina giriş kartları resepsiyondan teslim alınabilir. Konuyla ilgili sorularınız için bu mesaja yanıt verebilirsiniz.",
                    SendDate = now.AddDays(-5),
                    IsRead = true,
                    IsStarredByReceiver = false,
                    CategoryId = catDiger,
                    SenderCategoryId = catDiger,
                    ReceiverCategoryId = catDiger
                },

                // Gönderilenler (Son günler grafiğini beslemek için)
                new()
                {
                    SenderEmail = targetEmail,
                    ReceiverEmail = "ayse.demir@postane.com",
                    Subject = "Re: Q4 Sprint Planlama Sunumu Hazır",
                    MessageDetail = "Merhaba Ayşe,\n\nSunum taslağını tamamladım ve ilgili metrikleri güncelledim. Toplantıda görüşmek üzere.",
                    SendDate = now.AddHours(-5),
                    IsRead = true,
                    IsStarredBySender = true,
                    CategoryId = catIs,
                    SenderCategoryId = catIs,
                    ReceiverCategoryId = catIs
                },
                new()
                {
                    SenderEmail = targetEmail,
                    ReceiverEmail = "can.ozturk@postane.com",
                    Subject = "API Performans Test Sonuçları",
                    MessageDetail = "Selam Can,\n\nAsenkron sorgular ve indeks düzenlemeleri sonrası yanıt süreleri %40 iyileşti. İnceleyebilirsin.",
                    SendDate = now.AddDays(-2).AddHours(-1),
                    IsRead = false,
                    IsStarredBySender = false,
                    CategoryId = catIs,
                    SenderCategoryId = catIs,
                    ReceiverCategoryId = catIs
                },

                // Taslaklar
                new()
                {
                    SenderEmail = targetEmail,
                    ReceiverEmail = "mehmet.kaya@postane.com",
                    Subject = "2027 İlk Çeyrek Yazılım Lisans Talebi",
                    MessageDetail = "Merhaba Mehmet Bey,\n\nYeni dönem sunucu ve geliştirme araçları lisans listesini aşağıda paylaşıyorum...",
                    SendDate = now.AddHours(-6),
                    IsRead = false,
                    IsDraft = true,
                    CategoryId = catFinans,
                    SenderCategoryId = catFinans,
                    ReceiverCategoryId = catFinans
                },
                new()
                {
                    SenderEmail = targetEmail,
                    ReceiverEmail = "selin.yildiz@postane.com",
                    Subject = "Proje Sunumu İçin Teknik Notlar",
                    MessageDetail = "Merhaba Selin Hanım,\n\nSunum sırasında göstereceğimiz güvenlik ve SMTP yapılandırma adımlarını özetledim...",
                    SendDate = now.AddDays(-1),
                    IsRead = false,
                    IsDraft = true,
                    CategoryId = catEgitim,
                    SenderCategoryId = catEgitim,
                    ReceiverCategoryId = catEgitim
                },

                // Çöp Kutusu (Soft Delete örneği)
                new()
                {
                    SenderEmail = "mehmet.kaya@postane.com",
                    ReceiverEmail = targetEmail,
                    Subject = "Eski Test Sunucusu Bakım Duyurusu",
                    MessageDetail = "Bu bilgilendirme mesajı test ortamı bakımı tamamlandığı için arşive/çöp kutusuna taşınmıştır.",
                    SendDate = now.AddDays(-6),
                    IsRead = true,
                    IsDeletedByReceiver = true,
                    CategoryId = catDiger,
                    SenderCategoryId = catDiger,
                    ReceiverCategoryId = catDiger
                }
            };

            context.Messages.AddRange(demoMessages);
            await context.SaveChangesAsync();
        }
    }
}
