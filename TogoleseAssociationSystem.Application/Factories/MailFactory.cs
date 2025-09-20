using Microsoft.Extensions.Options;
using TogoleseSolidarity.Application.Configurations;

namespace TogoleseSolidarity.Application.Factories;

public class MailFactory(IOptionsSnapshot<MailSettings> options) : IMailFactory
{
    public MailSettings GetMailSettings => options.Value;
}
