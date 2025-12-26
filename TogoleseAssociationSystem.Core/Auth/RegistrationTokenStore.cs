namespace TogoleseSolidarity.Core.Auth;

public class RegistrationTokenStore : IRegistrationTokenStore
{
    private string? _registrationToken;
    public string? RegistrationToken => _registrationToken;
    public void SetRegistration(string token) => _registrationToken = token;
    public void ClearRegistration() => _registrationToken = null;
}
