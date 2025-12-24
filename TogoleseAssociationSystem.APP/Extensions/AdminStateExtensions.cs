using TogoleseSolidarity.Core.ServiceProvider;

namespace TogoleseSolidarity.APP.Extensions;

/// <summary>
/// Convenience extension to register AdminState.
/// Use in Program.cs: builder.Services.AddAppState();
/// </summary>
public static class AdminStateExtensions
{
    public static IServiceCollection AddAppState(this IServiceCollection services)
    {
        services.AddScoped<AdminState>();
        return services;
    }
}
