using TogoleseSolidarity.Application.Configurations;

namespace TogoleseSolidarity.Application.Factories;

public interface IMailFactory
{
    MailSettings GetMailSettings { get; }
}