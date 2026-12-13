using System.Globalization;
using BlazorBlueprint.Components;
using Microsoft.AspNetCore.Localization;
using Octopus.TariffAnalyser.DependencyInjection;
using Octopus.TariffAnalyser.Web.Components;
using OctopusEnergy.Client;

var ukCulture = CultureInfo.GetCultureInfo("en-GB");
CultureInfo.DefaultThreadCurrentCulture = ukCulture;
CultureInfo.DefaultThreadCurrentUICulture = ukCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    CultureInfo[] supported = [ukCulture];
    options.DefaultRequestCulture = new RequestCulture(ukCulture);
    options.SupportedCultures = supported;
    options.SupportedUICultures = supported;
});

builder.AddServiceDefaults();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddBlazorBlueprintComponents(configureTheme: options =>
{
    options.DetectSystemPreference = true;
    options.PersistToLocalStorage = true;
});

var octopusApiKey = builder.Configuration["OctopusEnergy:ApiKey"]
    ?? throw new InvalidOperationException("Configuration key 'OctopusEnergy:ApiKey' is not set.");

// Workaround for https://github.com/markheydon/octopus-energy-dotnet/issues/122
// AddOctopusEnergyClient uses handler-carried Basic auth; GraphQL viewer needs client-carried auth.
builder.Services.AddHttpClient(OctopusEnergyClientOptions.DefaultHttpClientName, client =>
{
    client.BaseAddress = new Uri(OctopusEnergyClient.DefaultBaseUrl);
});
builder.Services.AddSingleton<IOctopusEnergyClient>(sp =>
{
    var httpClient = sp.GetRequiredService<IHttpClientFactory>()
        .CreateClient(OctopusEnergyClientOptions.DefaultHttpClientName);
    return new OctopusEnergyClient(octopusApiKey, httpClient);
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

app.UseRequestLocalization();

app.UseAntiforgery();

app.MapDefaultEndpoints();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
