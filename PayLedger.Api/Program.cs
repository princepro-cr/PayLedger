using PayLedger.Api.Infrastructure;
using PayLedger.Application;
using PayLedger.Application.Abstractions;
using PayLedger.Infrastructure;
using PayLedger.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ----- Services (dependency injection) -----
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// TEMPORARY until Phase 4 (JWT login)
builder.Services.AddScoped<ICurrentUser, DevCurrentUser>();

var app = builder.Build();

// ----- HTTP pipeline (order matters) -----
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                // /openapi/v1.json
    app.MapScalarApiReference();     // /scalar  (interactive API docs)

    using var scope = app.Services.CreateScope();
    await DevDataSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();