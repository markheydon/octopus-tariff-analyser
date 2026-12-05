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

// GraphQL viewer discovery needs the API key on OctopusEnergyClient, not only on the handler.
// AddOctopusEnergyClient registers handler-carried auth, which fails obtainKrakenToken (KT-CT-1143).
builder.Services.AddHttpClient(OctopusEnergyClientOptions.DefaultHttpClientName, client =>
{
    client.BaseAddress = new Uri(OctopusEnergyClient.DefaultBaseUrl);
});
builder.Services.AddSingleton<IOctopusEnergyClient>(sp =>
{
    var apiKey = sp.GetRequiredService<IConfiguration>()["OCTOPUS_ENERGY_API_KEY"]
        ?? Environment.GetEnvironmentVariable("OCTOPUS_ENERGY_API_KEY")
        ?? string.Empty;
    var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient(OctopusEnergyClientOptions.DefaultHttpClientName);
    return new OctopusEnergyClient(apiKey, httpClient);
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
