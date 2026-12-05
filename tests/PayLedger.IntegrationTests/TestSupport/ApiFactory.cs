using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using PayLedger.Application.Abstractions;
using PayLedger.Infrastructure.Persistence;
using Testcontainers.MsSql;

namespace PayLedger.IntegrationTests.TestSupport;

/// <summary>
/// Starts the REAL API in memory, wired to a REAL SQL Server running in a
/// throw-away Docker container. One instance is shared by all tests.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly MsSqlContainer _sql =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public FakeWebhookPublisher Webhooks { get; } = new();

    public ApiFactory()
    {
        // Start SQL Server before the API boots (~10-20 seconds the first time).
        _sql.StartAsync().GetAwaiter().GetResult();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" = no User Secrets and no Key Vault. Tests bring their own settings.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:PayLedgerDb", _sql.GetConnectionString());
        builder.UseSetting("Jwt:SigningKey", "integration-tests-signing-key-0123456789abcdef");
        builder.UseSetting("Webhooks:Url", "http://localhost/not-used");
        builder.UseSetting("Webhooks:SigningSecret", "integration-tests-secret");
        builder.UseSetting("RateLimiting:AuthPerMinute", "1000");
        builder.UseSetting("RateLimiting:PaymentsPerMinute", "1000");

        builder.ConfigureTestServices(services =>
        {
            // Swap the real HTTP webhook sender for the recording fake.
            services.RemoveAll<IWebhookPublisher>();
            services.AddSingleton<IWebhookPublisher>(Webhooks);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // Create the tables in the fresh container using YOUR EF Core migrations.
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();

        return host;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _sql.DisposeAsync();
    }
}