//namespace TogoleseSolidarity.Core.ServiceProvider;

///// <summary>
///// Scoped service that holds the IsAdmin flag and notifies subscribers when it changes.
///// Register as scoped in Program.cs: builder.Services.AddScoped<AdminState>();
///// </summary>
//public class AdminState
//{
//    private bool _isAdmin;

//    /// <summary>
//    /// Current admin flag. Read-only; update via SetIsAdmin.
//    /// </summary>
//    public bool IsAdmin
//    {
//        get => _isAdmin;
//        private set => _isAdmin = value;
//    }

//    /// <summary>
//    /// Fired whenever the admin flag changes.
//    /// Components can subscribe to react (e.g. call StateHasChanged).
//    /// </summary>
//    public event Action? OnChange;

//    /// <summary>
//    /// Set the admin flag and notify subscribers if the value changed.
//    /// </summary>
//    public void SetIsAdmin(bool isAdmin)
//    {
//        if (_isAdmin == isAdmin) return;
//        _isAdmin = isAdmin;
//        NotifyStateChanged();
//    }

//    private void NotifyStateChanged() => OnChange?.Invoke();
//}
