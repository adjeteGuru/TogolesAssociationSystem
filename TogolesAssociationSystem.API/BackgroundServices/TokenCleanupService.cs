using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.BackgroundServices;

public class TokenCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TokenCleanupService> _logger;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(24); // Run once per day

    public TokenCleanupService(
        IServiceProvider serviceProvider,
        ILogger<TokenCleanupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Token Cleanup Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_cleanupInterval, stoppingToken);

                _logger.LogInformation("Running token cleanup at {Time}", DateTime.UtcNow);

                using (IServiceScope scope = _serviceProvider.CreateScope())
                {
                    ITokenRepository tokenRepository = scope.ServiceProvider.GetRequiredService<ITokenRepository>();
                    await tokenRepository.CleanupExpiredTokensAsync();
                }

                _logger.LogInformation("Token cleanup completed successfully");
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Token Cleanup Service is stopping");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during token cleanup");
            }
        }
    }
}
