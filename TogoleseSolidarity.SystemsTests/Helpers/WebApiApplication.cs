using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Infrastructure.Database;
using Xunit.Abstractions;

namespace TogoleseSolidarity.SystemsTests.Helpers;

//public class WebApiApplication : WebApplicationFactory<Program>
//{
//    private readonly ITestOutputHelper _testOutputHelper;

//    public WebApiApplication(ITestOutputHelper testOutputHelper)
//    {
//        _testOutputHelper = testOutputHelper;
//    }

//    protected override IHost CreateHost(IHostBuilder builder)
//    {
//        builder.UseEnvironment("Testing");

//        builder.ConfigureLogging(loggingBuilder =>
//        {
//            loggingBuilder.Services.AddSingleton<ILoggerProvider>(sp =>
//                new XUnitLoggerProvider(_testOutputHelper));
//        });

//        builder.ConfigureServices(services =>
//        {
//            // Remove existing AppDbContext registration
//            var descriptor = services.SingleOrDefault(d =>
//                d.ServiceType == typeof(DbContextOptions<AppDbContext>));
//            if (descriptor != null)
//            {
//                services.Remove(descriptor);
//            }

//            // Use a unique in-memory database for each test run
//            var inMemoryDatabaseName = $"InMemoryDbForTesting_{Guid.NewGuid()}";

//            services.AddDbContext<AppDbContext>(options =>
//                options.UseInMemoryDatabase(inMemoryDatabaseName));

//            // Ensure database is created
//            using var scope = services.BuildServiceProvider().CreateScope();
//            var appContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
//            var logger = scope.ServiceProvider.GetRequiredService<ILogger<WebApiApplication>>();

//            try
//            {
//                var isInMemory = string.Equals(
//                    appContext.Database.ProviderName,
//                    "Microsoft.EntityFrameworkCore.InMemory",
//                    StringComparison.OrdinalIgnoreCase);

//                if (!isInMemory)
//                {
//                    appContext.Database.Migrate();
//                }

//                appContext.Database.EnsureCreated();
//            }
//            catch (Exception ex)
//            {
//                logger.LogError(ex, "An error occurred seeding the database with test messages. Error: {Message}", ex.Message);
//                throw;
//            }
//        });

//        return base.CreateHost(builder);
//    }
//}
