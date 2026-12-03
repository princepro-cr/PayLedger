using Microsoft.Extensions.DependencyInjection;
using PayLedger.Application.Wallets;

namespace PayLedger.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IWalletService, WalletService>();
        return services;
    }
}