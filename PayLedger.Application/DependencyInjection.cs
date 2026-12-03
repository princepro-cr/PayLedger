using Microsoft.Extensions.DependencyInjection;
using PayLedger.Application.Wallets;
using PayLedger.Application.Transfers;

namespace PayLedger.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IWalletService, WalletService>();
        services.AddScoped<ITransferService, TransferService>();

        return services;


    }
}