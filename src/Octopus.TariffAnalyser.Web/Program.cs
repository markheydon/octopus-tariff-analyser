using BlazorBlueprint.Components;
using Octopus.TariffAnalyser.Web.Components;
using Octopus.TariffAnalyser.Web.Services;
using OctopusEnergy.Client;
using OctopusEnergy.Client.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddBlazorBlueprintComponents();

builder.Services.AddOctopusEnergyClient(options =>
{
    options.ApiKey = builder.Configuration["OCTOPUS_ENERGY_API_KEY"]
        ?? Environment.GetEnvironmentVariable("OCTOPUS_ENERGY_API_KEY")
        ?? string.Empty;
});

builder.Services.AddScoped<AgilePeriodReportService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapDefaultEndpoints();

app.Run();
