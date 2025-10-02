namespace TogoleseSolidarity.Domain.Interfaces
{
    public interface IMailService
    {
        Task SendEmailAsync(string subject, string message);
    }
}