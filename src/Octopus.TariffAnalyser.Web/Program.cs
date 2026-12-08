using BlazorBlueprint.Components;
using Octopus.TariffAnalyser.DependencyInjection;
using Octopus.TariffAnalyser.Web.Components;
using OctopusEnergy.Client.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddBlazorBlueprintComponents(configureTheme: options =>
{
    options.DetectSystemPreference = true;
    options.PersistToLocalStorage = true;
});

builder.Services.AddOctopusEnergyClient(options =>
{
    options.ApiKey = builder.Configuration["OctopusEnergy:ApiKey"]
        ?? throw new InvalidOperationException("Configuration key 'OctopusEnergy:ApiKey' is not set.");
});

builder.Services.AddAgilePeriodCostCore();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapDefaultEndpoints();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
