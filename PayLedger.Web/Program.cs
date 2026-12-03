using PayLedger.Web.Components;
using PayLedger.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
// Who is signed in (one per browser tab) + the typed client that calls the API.
builder.Services.AddScoped<UserSession>();
builder.Services.AddHttpClient<PayLedgerApiClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["PayLedgerApi:BaseUrl"]
        ?? throw new InvalidOperationException("PayLedgerApi:BaseUrl is missing in appsettings.json.")));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
