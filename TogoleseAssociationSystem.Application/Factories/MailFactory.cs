using Microsoft.Extensions.Options;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Factories;

public class MailFactory(IOptionsSnapshot<MailSettings> options) : IMailFactory
{
    public MailSettings GetMailSettings => options.Value;
}
