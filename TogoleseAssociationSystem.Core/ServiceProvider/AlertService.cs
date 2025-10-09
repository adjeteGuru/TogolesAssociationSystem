using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Core.ServiceProvider;

public class AlertService : IAlertService
{
    public event Action<string?>? OnAlert;

    public void ShowAlert(string message)
    {
        // Fire the event for any UI subscribers
        OnAlert?.Invoke(message);
    }
}
