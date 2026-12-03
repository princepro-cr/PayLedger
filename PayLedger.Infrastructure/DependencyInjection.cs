using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayLedger.Application.Abstractions;
using PayLedger.Infrastructure.Persistence;
using PayLedger.Infrastructure.Webhooks;

namespace PayLedger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PayLedgerDb")
            ?? throw new InvalidOperationException(
                "Connection string 'PayLedgerDb' is missing. Add it to User Secrets (local) or Key Vault (Azure).");

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        // Application asks for IAppDbContext; it gets the real AppDbContext.
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        // Webhooks: typed HttpClient + retries, timeouts and a circuit breaker.
        services.Configure<WebhookOptions>(configuration.GetSection(WebhookOptions.SectionName));
        services.AddHttpClient<IWebhookPublisher, WebhookPublisher>()
            .AddStandardResilienceHandler(o =>
            {
                o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
                o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
            });

        return services;
    }
}