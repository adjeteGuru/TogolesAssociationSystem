namespace TogoleseSolidarity.Core.Auth;

public interface IRegistrationTokenStore
{
    string? RegistrationToken { get; }
    void SetRegistration(string token);
    void ClearRegistration();
}
