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
            await SeedDemoUsersAndMessagesAsync(scope.ServiceProvider, context);
        }

        private static async Task SeedDemoUsersAndMessagesAsync(IServiceProvider scopedServices, EmailContext context)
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
                    await userManager.CreateAsync(colleague, "Zelora123");
                }
            }

            var categories = await context.Categories.ToListAsync();
            int GetCatId(string name) =>
                categories.FirstOrDefault(c => string.Equals(c.CategoryName, name, StringComparison.OrdinalIgnoreCase))?.CategoryId
                ?? categories.First().CategoryId;

            // İsteğe bağlı: appsettings.Development.json içinde "DemoSettings:SeedEmail" tanımlıysa
            // yalnızca o yerel hesaba son 7 günlük örnek mesajlar eklenir (GitHub kodunda kişisel mail tutulmaz).
            var configuration = scopedServices.GetRequiredService<IConfiguration>();
            var configuredSeedEmail = configuration["DemoSettings:SeedEmail"];
            if (!string.IsNullOrWhiteSpace(configuredSeedEmail))
            {
                var targetUser = await userManager.FindByEmailAsync(configuredSeedEmail.Trim());
                if (targetUser?.Email != null)
                {
                    var weekStart = DateTime.Today.AddDays(-6);
                    var hasRecentIncoming = await context.Messages.AnyAsync(m =>
                        m.ReceiverEmail == targetUser.Email && m.SendDate >= weekStart);

                    if (!hasRecentIncoming)
                    {
                        context.Messages.AddRange(BuildDemoMessagesFor(targetUser.Email, GetCatId));
                    }
                }
            }

            await context.SaveChangesAsync();
        }

        private static List<Message> BuildDemoMessagesFor(string targetEmail, Func<string, int> getCatId)
        {
            var catIs = getCatId("İş");
            var catKisisel = getCatId("Kişisel");
            var catOnemli = getCatId("Önemli");
            var catEgitim = getCatId("Eğitim");
            var catFinans = getCatId("Finans");
            var catDiger = getCatId("Diğer");
            var now = DateTime.Now;

            return new List<Message>
            {
                // Gelen Kutusu (Bugün - Okunmamış & Yıldızlı)
                new()
                {
                    SenderEmail = "ayse.demir@postane.com",
                    ReceiverEmail = targetEmail,
                    Subject = "Zelora Yeni Dönem Sunum Planı ve Yol Haritası",
                    MessageDetail = "Merhaba,\n\nProje sunumunda öne çıkaracağımız Dashboard grafikleri, karanlık tema ve güvenlik akışlarının son kontrol listesini hazırladım. Bugün kısaca üzerinden geçebiliriz.\n\nİyi çalışmalar,\nAyşe Demir",
                    SendDate = now.AddMinutes(-28),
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
                    Subject = "Ocak Ayı Bütçe Planı ve Lisans Onayı",
                    MessageDetail = "Selamlar,\n\nYeni yıl sunucu ve e-posta altyapı bütçe tablosu güncellendi. Uygun olduğunuzda onayınızı rica ediyorum.\n\nTeşekkürler,\nMehmet Kaya",
                    SendDate = now.AddHours(-2),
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
                    Subject = "SMTP & Güvenlik Test Notları",
                    MessageDetail = "Merhaba,\n\nE-posta doğrulama kodu için 3 dakikalık süre sınırı, 5 hatalı giriş kilitleme ve CSRF doğrulaması başarıyla kontrol edildi. Canlıya alınmaya hazır.\n\nKolay gelsin,\nCan Öztürk",
                    SendDate = now.AddDays(-1).AddHours(-1),
                    IsRead = false,
                    IsStarredByReceiver = true,
                    CategoryId = catIs,
                    SenderCategoryId = catIs,
                    ReceiverCategoryId = catIs
                },
                new()
                {
                    SenderEmail = "selin.yildiz@postane.com",
                    ReceiverEmail = targetEmail,
                    Subject = "12. Dönem Bootcamp Final Değerlendirme Takvimi",
                    MessageDetail = "Merhaba,\n\nFinal sunumları bu hafta gerçekleştirilecektir. Sunumda mimari yapı, Identity entegrasyonu ve kullanıcı bazlı etiketleme/silme mantığına değinmenizi öneririz.\n\nBaşarılar,\nSelin Yıldız",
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
                    Subject = "Yeni Yıl Ekip Buluşması Hatırlatması",
                    MessageDetail = "Herkese merhaba!\n\nYeni yılın ilk ekip kahvesi Cuma saat 15:00'te ortak alanda yapılacaktır. Katılım durumunuzu yanıtlarsanız seviniriz.\n\nSevgiler,\nZeynep",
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
                    Subject = "Arayüz ve Karanlık Tema Geri Bildirimleri",
                    MessageDetail = "Merhaba,\n\nYeni mor-siyah karanlık tema ve iki sütunlu giriş ekranı kullanıcı testlerinde çok beğenildi. Eline sağlık!",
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
                    Subject = "Erişim Kartları ve Ofis Bilgilendirmesi",
                    MessageDetail = "Merhaba,\n\nYeni dönem ofis giriş kartları güncellendi. Sorularınız olursa bu mesaja dönüş yapabilirsiniz.",
                    SendDate = now.AddDays(-5),
                    IsRead = true,
                    IsStarredByReceiver = false,
                    CategoryId = catDiger,
                    SenderCategoryId = catDiger,
                    ReceiverCategoryId = catDiger
                },

                // Gönderilenler (7 günlük grafik için çeşitli günlere dağıtılmış)
                new()
                {
                    SenderEmail = targetEmail,
                    ReceiverEmail = "ayse.demir@postane.com",
                    Subject = "Re: Zelora Sunum Dosyası Son Hali",
                    MessageDetail = "Merhaba Ayşe,\n\nGrafikleri ve ekran görüntülerini güncelledim, sunuma hazırım.",
                    SendDate = now.AddHours(-4),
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
                    Subject = "Performans ve Sorgu İyileştirmeleri",
                    MessageDetail = "Selam Can,\n\nAsync/await ve LINQ filtre düzenlemeleri sonrası liste açılış hızı belirgin şekilde arttı.",
                    SendDate = now.AddDays(-1).AddHours(-3),
                    IsRead = false,
                    IsStarredBySender = false,
                    CategoryId = catIs,
                    SenderCategoryId = catIs,
                    ReceiverCategoryId = catIs
                },
                new()
                {
                    SenderEmail = targetEmail,
                    ReceiverEmail = "mehmet.kaya@postane.com",
                    Subject = "Aralık Dönemi Harcama Özeti",
                    MessageDetail = "Merhaba Mehmet Bey,\n\nİstediğiniz özet tabloyu kontrol edip ilettim. İyi çalışmalar.",
                    SendDate = now.AddDays(-3).AddHours(-2),
                    IsRead = true,
                    IsStarredBySender = false,
                    CategoryId = catFinans,
                    SenderCategoryId = catFinans,
                    ReceiverCategoryId = catFinans
                },
                new()
                {
                    SenderEmail = targetEmail,
                    ReceiverEmail = "selin.yildiz@postane.com",
                    Subject = "Proje Teslim ve Dokümantasyon Bilgisi",
                    MessageDetail = "Merhaba Selin Hanım,\n\nZelora projesi tüm case maddeleriyle birlikte tamamlandı ve sunum PDF'i hazırlandı.",
                    SendDate = now.AddDays(-5).AddHours(-1),
                    IsRead = false,
                    IsStarredBySender = false,
                    CategoryId = catEgitim,
                    SenderCategoryId = catEgitim,
                    ReceiverCategoryId = catEgitim
                },

                // Taslaklar
                new()
                {
                    SenderEmail = targetEmail,
                    ReceiverEmail = "mehmet.kaya@postane.com",
                    Subject = "2027 İlk Çeyrek Lisans Yenileme Talebi",
                    MessageDetail = "Merhaba Mehmet Bey,\n\nYeni dönem için gerekli yazılım lisanslarını liste halinde hazırlıyorum...",
                    SendDate = now.AddHours(-5),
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
                    Subject = "Sunum Sırasında Vurgulanacak Teknik Başlıklar",
                    MessageDetail = "1) ASP.NET Core Identity\n2) MailKit & MimeKit 6 haneli doğrulama\n3) Kullanıcı bazlı soft delete...",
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
                    Subject = "Tamamlanan Bakım Duyurusu (Arşiv)",
                    MessageDetail = "Planlı sistem bakımı tamamlandığı için bu mesaj çöp kutusuna taşınmıştır.",
                    SendDate = now.AddDays(-6),
                    IsRead = true,
                    IsDeletedByReceiver = true,
                    CategoryId = catDiger,
                    SenderCategoryId = catDiger,
                    ReceiverCategoryId = catDiger
                },
                new()
                {
                    SenderEmail = targetEmail,
                    ReceiverEmail = "zeynep.arslan@postane.com",
                    Subject = "Eski Toplantı Notları",
                    MessageDetail = "Güncel toplantı notu gönderildiği için bu eski kopya silinmiştir.",
                    SendDate = now.AddDays(-4),
                    IsRead = true,
                    IsDeletedBySender = true,
                    CategoryId = catKisisel,
                    SenderCategoryId = catKisisel,
                    ReceiverCategoryId = catKisisel
                }
            };
        }
    }
}
