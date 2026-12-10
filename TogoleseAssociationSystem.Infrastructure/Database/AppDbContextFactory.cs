using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace TogoleseSolidarity.Infrastructure.Database;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var apiSettingsDirectory = FindApiSettingsDirectory();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(apiSettingsDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = environment == "Development"
            ? configuration.GetConnectionString("DefaultConnectionString")
            : configuration.GetConnectionString("WebConnectionString");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string not found for environment: {environment}. " +
                $"Looking for: {(environment == "Development" ? "DefaultConnectionString" : "WebConnectionString")}");
        }

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }

    private static string FindApiSettingsDirectory()
    {
        foreach (var startPath in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var directory = new DirectoryInfo(startPath);
            while (directory is not null)
            {
                var apiDirectory = Path.Combine(directory.FullName, "TogolesAssociationSystem.API");
                if (Directory.Exists(apiDirectory))
                {
                    return apiDirectory;
                }

                directory = directory.Parent;
            }
        }

        return Directory.GetCurrentDirectory();
    }
}
