using ServerAdmin.Components;
using ServerAdmin.Endpoints;
using ServerAdmin.Hubs;
using ServerAdmin.Services;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

AdminOptions adminOptions = new AdminOptions();
builder.Configuration.GetSection(AdminOptions.SectionName).Bind(adminOptions);

builder.Services.AddSingleton(adminOptions);
builder.Services.AddSingleton<AdminDatabaseService>();
builder.Services.AddSingleton<ServerConfigService>();
builder.Services.AddSingleton<MapGridService>();
builder.Services.AddSingleton<TelemetryBroadcasterService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<TelemetryBroadcasterService>());

builder.Services.AddSignalR();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

WebApplication app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapAdminApi();
app.MapHub<AdminHub>("/hubs/admin");
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program { }
