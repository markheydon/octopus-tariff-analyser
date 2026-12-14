var builder = DistributedApplication.CreateBuilder(args);

var octopusApiKey = builder.AddParameter("octopus-energy-api-key", secret: true);

builder.AddDotnetProject("web", "../Octopus.TariffAnalyser.Web/Octopus.TariffAnalyser.Web.csproj", o => o.LaunchProfileName = "https")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithEnvironment("OctopusEnergy__ApiKey", octopusApiKey);

builder.Build().Run();
