using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MYAcademy_IdentityEmailProject.Settings;

namespace MYAcademy_IdentityEmailProject.Services
{
    public class EmailService : IEmailService
    {
        private readonly SmtpSettings _smtpSettings;

        public EmailService(IOptions<SmtpSettings> smtpSettings)
        {
            _smtpSettings = smtpSettings.Value;
        }

        public async Task SendEmailAsync(string toEmail, string toName, string subject, string body, bool isHtml = false)
        {
            var senderEmail = _smtpSettings.SenderEmail?.Trim() ?? string.Empty;
            var appPassword = (_smtpSettings.Password ?? string.Empty).Replace(" ", string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(appPassword))
            {
                throw new InvalidOperationException(
                    "SMTP bilgileri tanımlanmamış. Lütfen appsettings.Development.json veya User Secrets içine SenderEmail ve 16 haneli Google Uygulama Şifresini girin.");
            }

            if (_smtpSettings.Host.Contains("gmail.com", StringComparison.OrdinalIgnoreCase) && appPassword.Length != 16)
            {
                throw new InvalidOperationException(
                    "Gmail SMTP normal şifrenizi kabul etmez. Lütfen Google Hesabınızdan (myaccount.google.com/apppasswords) 16 karakterli bir Uygulama Şifresi oluşturup appsettings.Development.json içindeki Password alanına yazın.");
            }

            var mimeMessage = new MimeMessage();
            mimeMessage.From.Add(new MailboxAddress(_smtpSettings.SenderName, senderEmail));
            mimeMessage.To.Add(new MailboxAddress(toName, toEmail));
            mimeMessage.Subject = subject;

            var bodyBuilder = new BodyBuilder();
            if (isHtml)
            {
                bodyBuilder.HtmlBody = body;
            }
            else
            {
                bodyBuilder.TextBody = body;
            }
            mimeMessage.Body = bodyBuilder.ToMessageBody();

            using var smtpClient = new SmtpClient();
            try
            {
                var socketOption = _smtpSettings.Port == 465
                    ? SecureSocketOptions.SslOnConnect
                    : SecureSocketOptions.StartTls;

                await smtpClient.ConnectAsync(_smtpSettings.Host, _smtpSettings.Port, socketOption);
                await smtpClient.AuthenticateAsync(senderEmail, appPassword);
                await smtpClient.SendAsync(mimeMessage);
                await smtpClient.DisconnectAsync(true);
            }
            catch (AuthenticationException)
            {
                throw new InvalidOperationException(
                    "Gmail kimlik doğrulaması başarısız oldu. Gönderici e-posta adresinizi ve 16 karakterli Google Uygulama Şifrenizi kontrol edin (normal hesap şifresi çalışmaz).");
            }
        }
    }
}
