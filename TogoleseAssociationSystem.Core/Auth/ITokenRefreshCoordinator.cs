namespace TogoleseSolidarity.Core.Auth;

public interface ITokenRefreshCoordinator
{
    Task<string?> RefreshAsync(Func<Task<string?>> refreshAction);
}
