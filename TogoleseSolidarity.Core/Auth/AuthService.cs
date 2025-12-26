public async Task<bool> Register(MemberRegisterRequestModel registerRequest)
{
    var res = await _http.PostAsJsonAsync("api/authentication/register", registerRequest);
    if (!res.IsSuccessStatusCode) return false;

    // If server returns a registration token, store it (do NOT notify auth state)
    var content = await res.Content.ReadAsStringAsync();
    if (!string.IsNullOrWhiteSpace(content))
    {
        try
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var reg = JsonSerializer.Deserialize<RegistrationResponse>(content, options);
            if (!string.IsNullOrEmpty(reg?.RegistrationToken))
            {
                // Injection: IRegistrationTokenStore should be injected into this service (add to ctor)
                _registrationTokenStore.SetRegistration(reg.RegistrationToken);
                return true;
            }
        }
        catch { /* ignore and fallthrough */ }
    }

    // fallback: behave as before (optionally attempt normal login)
    return true;
}