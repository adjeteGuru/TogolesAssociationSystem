using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TogoleseSolidarity.Functions;

IHost host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureAppConfiguration(config =>
    {
        config.AddJsonFile("local.settings.json", optional: true, reloadOnChange: true);
        config.AddEnvironmentVariables();
    })
    .ConfigureServices((context, services) =>
    {
        services.Configure<ProxyOptions>(
            context.Configuration.GetSection("Proxy"));

        string? apiBaseUrl =
            context.Configuration["Proxy:ApiBaseUrl"];

        if (string.IsNullOrWhiteSpace(apiBaseUrl))
        {
            throw new InvalidOperationException(
                "Proxy:ApiBaseUrl is missing.");
        }

        services.AddHttpClient("ProxyApi", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });
    })
    .ConfigureLogging(logging =>
    {
        logging.AddConsole();
    })
    .Build();

host.Run();
