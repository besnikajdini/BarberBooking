using BarberBooking.Web.Components;
using BarberBooking.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var apiBaseUrl = new Uri(builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5270/");
builder.Services.AddHttpClient<BookingApiClient>(client => client.BaseAddress = apiBaseUrl);
builder.Services.AddHttpClient<AdminApiClient>(client => client.BaseAddress = apiBaseUrl);
builder.Services.AddScoped<AuthSession>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
