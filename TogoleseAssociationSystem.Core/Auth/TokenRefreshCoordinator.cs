namespace TogoleseSolidarity.Core.Auth;

public sealed class TokenRefreshCoordinator : ITokenRefreshCoordinator
{
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private Task<string?>? _runningRefreshTask;

    public async Task<string?> RefreshAsync(Func<Task<string?>> refreshAction)
    {
        Task<string?> refreshTask;

        await _refreshLock.WaitAsync();

        try
        {
            if (_runningRefreshTask == null ||
                _runningRefreshTask.IsCompleted)
            {
                _runningRefreshTask = refreshAction();
            }

            refreshTask = _runningRefreshTask;
        }
        finally
        {
            _refreshLock.Release();
        }

        return await refreshTask;
    }
}
