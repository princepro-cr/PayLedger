using Azure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PayLedger.Api.Infrastructure;
using PayLedger.Application;
using PayLedger.Application.Abstractions;
using PayLedger.Infrastructure;
using PayLedger.Infrastructure.Auth;
using PayLedger.Infrastructure.Persistence;
using Scalar.AspNetCore;
using System.Text;
using Microsoft.EntityFrameworkCore;
 
var builder = WebApplication.CreateBuilder(args);


// Load secrets from Azure Key Vault when a vault is configured.
// "Jwt--SigningKey" in the vault becomes "Jwt:SigningKey" here.
var keyVaultUri = builder.Configuration["KeyVault:Uri"];
if (!string.IsNullOrWhiteSpace(keyVaultUri))
{
    builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUri), new DefaultAzureCredential());
}

// ----- Services (dependency injection) -----
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Who is calling? Read from the validated JWT.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, JwtCurrentUser>();

// Authentication: check every incoming JWT (signature, issuer, audience, expiry).
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;
        bearer.MapInboundClaims = false; // keep "sub" as "sub"
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

// Authorization: SECURE BY DEFAULT. Every endpoint needs a valid token
// unless it is explicitly marked [AllowAnonymous].
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddPayLedgerRateLimiting(builder.Configuration);

// Health check: lets the UI, Docker and Azure ask "are you alive?"
builder.Services.AddHealthChecks();

var app = builder.Build();


// Docker / first run: create or update the database tables automatically.
// Off by default; docker compose turns it on with Database__MigrateOnStartup=true.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// ----- HTTP pipeline (order matters) -----
app.UseExceptionHandler();
app.UseSecurityHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}
else
{
    app.UseHsts();   // tell browsers: HTTPS only, always
}

app.UseHttpsRedirection();
app.UseAuthentication();   // 1. who are you?
app.UseAuthorization();    // 2. are you allowed?
app.UseRateLimiter();      // 3. are you going too fast?

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();   // GET /health -> "Healthy"
app.Run();