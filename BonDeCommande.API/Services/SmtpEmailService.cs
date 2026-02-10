using BonDeCommande.API.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace BonDeCommande.API.Services
{
    public class SmtpEmailService : IEmailService
    {
        private readonly SmtpSettings _settings;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IOptions<SmtpSettings> settings, ILogger<SmtpEmailService> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task SendEmailWithAttachmentAsync(string toEmail, string subject, string body, byte[] attachment, string fileName)
        {
            var attachments = new Dictionary<string, byte[]> { { fileName, attachment } };
            await SendEmailWithAttachmentsAsync(toEmail, subject, body, attachments);
        }

        public async Task SendEmailWithAttachmentsAsync(string toEmail, string subject, string body, Dictionary<string, byte[]> attachments)
        {
            if (!_settings.Enabled)
            {
                _logger.LogInformation("SMTP disabled; skipping email with {Count} attachment(s) to {toEmail}.", attachments.Count, toEmail);
                return;
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
            message.To.Add(new MailboxAddress("", toEmail));
            message.Subject = subject;

            var builder = new BodyBuilder
            {
                HtmlBody = body
            };

            foreach (var kvp in attachments)
            {
                builder.Attachments.Add(kvp.Key, kvp.Value);
            }

            message.Body = builder.ToMessageBody();

            using var client = new SmtpClient();
            try
            {
                await client.ConnectAsync(_settings.Server, _settings.Port, _settings.EnableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None);
                
                if (!string.IsNullOrEmpty(_settings.Username))
                {
                    await client.AuthenticateAsync(_settings.Username, _settings.Password);
                }

                await client.SendAsync(message);
                await client.DisconnectAsync(true);
                
                _logger.LogInformation("Email avec {Count} pièce(s) jointe(s) envoyé avec succès à {toEmail}", attachments.Count, toEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'envoi de l'email à {toEmail}", toEmail);
                throw;
            }
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            if (!_settings.Enabled)
            {
                _logger.LogInformation("SMTP disabled; skipping email to {toEmail}.", toEmail);
                return;
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
            message.To.Add(new MailboxAddress("", toEmail));
            message.Subject = subject;

            var builder = new BodyBuilder
            {
                HtmlBody = body
            };

            message.Body = builder.ToMessageBody();

            using var client = new SmtpClient();
            try
            {
                await client.ConnectAsync(_settings.Server, _settings.Port, _settings.EnableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None);
                
                if (!string.IsNullOrEmpty(_settings.Username))
                {
                    await client.AuthenticateAsync(_settings.Username, _settings.Password);
                }

                await client.SendAsync(message);
                await client.DisconnectAsync(true);
                
                _logger.LogInformation("Email simple envoyé avec succès à {toEmail}", toEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'envoi de l'email simple à {toEmail}", toEmail);
                throw;
            }
        }

        public async Task SendEmailToMultipleAsync(IEnumerable<string> toEmails, string subject, string body)
        {
            if (!_settings.Enabled)
            {
                _logger.LogInformation("SMTP disabled; skipping multi-recipient email.");
                return;
            }

            var emailList = toEmails.Where(e => !string.IsNullOrEmpty(e) && e.Contains("@")).ToList();
            if (!emailList.Any())
            {
                _logger.LogWarning("SendEmailToMultipleAsync: Aucun email valide fourni.");
                return;
            }

            foreach (var email in emailList)
            {
                try
                {
                    await SendEmailAsync(email, subject, body);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de l'envoi de l'email à {email}", email);
                    // Continue sending to other recipients
                }
            }
        }

        public async Task SendEmailWithAttachmentToMultipleAsync(IEnumerable<string> toEmails, string subject, string body, byte[] attachment, string fileName)
        {
            if (!_settings.Enabled)
            {
                _logger.LogInformation("SMTP disabled; skipping multi-recipient email with attachment {fileName}.", fileName);
                return;
            }

            var emailList = toEmails.Where(e => !string.IsNullOrEmpty(e) && e.Contains("@")).ToList();
            if (!emailList.Any())
            {
                _logger.LogWarning("SendEmailWithAttachmentToMultipleAsync: Aucun email valide fourni.");
                return;
            }

            foreach (var email in emailList)
            {
                try
                {
                    await SendEmailWithAttachmentAsync(email, subject, body, attachment, fileName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de l'envoi de l'email avec pièce jointe à {email}", email);
                    // Continue sending to other recipients
                }
            }
        }
    }
}

