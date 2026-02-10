namespace BonDeCommande.API.Services
{
    public interface IEmailService
    {
        Task SendEmailWithAttachmentAsync(string toEmail, string subject, string body, byte[] attachment, string fileName);
        Task SendEmailWithAttachmentsAsync(string toEmail, string subject, string body, Dictionary<string, byte[]> attachments);
        Task SendEmailAsync(string toEmail, string subject, string body);
        
        // Multi-recipient methods
        Task SendEmailToMultipleAsync(IEnumerable<string> toEmails, string subject, string body);
        Task SendEmailWithAttachmentToMultipleAsync(IEnumerable<string> toEmails, string subject, string body, byte[] attachment, string fileName);
    }
}
