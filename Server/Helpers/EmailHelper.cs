using System;
using System.Configuration;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace Server.Helpers
{
    public static class EmailHelper
    {
        /// <summary>
        /// Sends an email using SMTP. Replaces NodeMailer from the MERN backend.
        /// Ensure SMTP credentials are configured appropriately.
        /// </summary>
        public static async Task SendEmailAsync(string to, string subject, string body)
        {
            var host = ConfigurationManager.AppSettings["SmtpHost"] ?? "smtp.yourserver.com";
            var portStr = ConfigurationManager.AppSettings["SmtpPort"];
            int port = 587;
            if (!string.IsNullOrWhiteSpace(portStr))
            {
                int.TryParse(portStr, out port);
            }
            var username = ConfigurationManager.AppSettings["SmtpUsername"] ?? "username";
            var password = ConfigurationManager.AppSettings["SmtpPassword"] ?? "password";
            var fromEmail = ConfigurationManager.AppSettings["SmtpFromEmail"] ?? "noreply@yourserver.com";

            using (var client = new SmtpClient(host, port))
            {
                client.Credentials = new NetworkCredential(username, password);
                client.EnableSsl = true;

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };
                mailMessage.To.Add(to);

                await client.SendMailAsync(mailMessage);
            }
        }

        public static string GenerateVerificationOtpEmailTemplate(int verificationCode)
        {
            return $"<h3>Your Verification Code is: {verificationCode}</h3>";
        }

        public static string GenerateForgotPasswordEmailTemplate(string resetUrl)
        {
            return $"<h3>Click the following link to reset your password: <a href='{resetUrl}'>{resetUrl}</a></h3>";
        }
    }
}
