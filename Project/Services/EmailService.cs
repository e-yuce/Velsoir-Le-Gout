using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using Project.Models;

namespace Project.Services
{
    public class EmailService : IEmailService
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

        private readonly EmailSettings _emailSettings;
        private readonly IHostEnvironment _environment;
        private readonly ILogger<EmailService> _logger;

        public EmailService(
            IOptions<EmailSettings> emailSettings,
            IHostEnvironment environment,
            ILogger<EmailService> logger)
        {
            _emailSettings = emailSettings.Value;
            _environment = environment;
            _logger = logger;
        }

        public async Task SendAsync(string toEmail, string subject, string body)
        {
            // Lets a developer follow the links in emails without a mail account.
            if (_environment.IsDevelopment() && string.IsNullOrEmpty(_emailSettings.FromEmail))
            {
                _logger.LogInformation("Email is not set up, so this was not sent.\nTo: {To}\n{Subject}\n\n{Body}",
                    toEmail, subject, body);
                return;
            }

            using var client = new SmtpClient(_emailSettings.Host, _emailSettings.Port)
            {
                EnableSsl = _emailSettings.EnableSsl
            };

            if (!string.IsNullOrEmpty(_emailSettings.Username))
            {
                client.Credentials = new NetworkCredential(_emailSettings.Username, _emailSettings.Password);
            }

            using var message = new MailMessage
            {
                From = new MailAddress(_emailSettings.FromEmail, _emailSettings.FromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };

            message.To.Add(toEmail);

            // SmtpClient.Timeout does not apply to the async methods.
            using var timeout = new CancellationTokenSource(Timeout);
            await client.SendMailAsync(message, timeout.Token);
        }
    }
}
