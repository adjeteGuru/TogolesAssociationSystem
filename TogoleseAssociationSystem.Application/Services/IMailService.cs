
namespace TogoleseSolidarity.Application.Services
{
    public interface IMailService
    {
        Task SendEmailAsync(string subject, string message);
    }
}