var builder = DistributedApplication.CreateBuilder(args);

var apiKey = builder.AddParameter("octopus-api-key", secret: true);

builder.AddDotnetProject("web", "../Octopus.TariffAnalyser.Web/Octopus.TariffAnalyser.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithEnvironment("OCTOPUS_ENERGY_API_KEY", apiKey);

builder.Build().Run();
