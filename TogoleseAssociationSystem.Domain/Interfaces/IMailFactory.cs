using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IMailFactory
{
    MailSettings GetMailSettings { get; }
}