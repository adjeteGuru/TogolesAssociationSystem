using TogoleseSolidarity.Application.Factories;

namespace TogoleseSolidarity.Application.Services;

public class LocalMailService(IMailFactory mailFactory) : IMailService
{
    public Task SendEmailAsync(string subject, string message)
    {
        var mailSettings = mailFactory.GetMailSettings;
        if (string.IsNullOrEmpty(mailSettings.MailTo) || string.IsNullOrEmpty(mailSettings.MailFrom))
        {
            throw new ArgumentException("Mail settings are not properly configured.");
        }
        // Simulate sending email by logging to the console
        Console.WriteLine("Simulating email sending...");
        Console.WriteLine($"Mail from: {mailSettings.MailFrom} to {mailSettings.MailTo}, with {nameof(LocalMailService)}");

        Console.WriteLine($"Subject: {subject}");
        Console.WriteLine($"Message: {message}");
        return Task.CompletedTask;
    }
}
