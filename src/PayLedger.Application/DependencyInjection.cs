using Microsoft.Extensions.DependencyInjection;
using PayLedger.Application.Auth;
using PayLedger.Application.Transfers;
using PayLedger.Application.Wallets;

namespace PayLedger.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IWalletService, WalletService>();
        services.AddScoped<ITransferService, TransferService>();
        services.AddScoped<IAuthService, AuthService>();

        return services;


    }
}