using System.Net;
using NSubstitute;
using Octopus.TariffAnalyser.AgilePeriodCost;
using Octopus.TariffAnalyser.AgilePeriodCost.Errors;
using Octopus.TariffAnalyser.Octopus;
using OctopusEnergy.Client;
using OctopusEnergy.Client.Models.Accounts;
using OctopusEnergy.Client.Models.Consumption;
using OctopusEnergy.Client.Models.Viewer;
using OctopusEnergy.Client.Services.Accounts;
using OctopusEnergy.Client.Services.Consumption;
using OctopusEnergy.Client.Services.Viewer;

namespace Octopus.TariffAnalyser.Tests.Octopus;

public sealed class OctopusEnergyIntegrationMappingTests
{
    [Fact]
    public async Task GetAccountsAsync_AccessDenied_UsesNeutralAccessWording()
    {
        var client = Substitute.For<IOctopusEnergyClient>();
        var viewer = Substitute.For<IViewerService>();
        client.Viewer.Returns(viewer);
        viewer.GetViewerAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<ViewerDetail>(
                new OctopusEnergyHttpException(HttpStatusCode.Unauthorized, "Unauthorized")));

        var integration = new OctopusEnergyIntegration(client);
        var result = await integration.GetAccountsAsync(CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(AgilePeriodCostErrorKind.AccessDenied, result.Error!.Kind);
        Assert.True(result.Error.CanRetry);
        Assert.True(result.Error.UseNeutralAccessWording);
        AssertNeutralAccessCopy(result.Error.Message);
    }

    [Fact]
    public async Task GetAccountsAsync_SdkAccountWithAddress_MapsDisplayAddress()
    {
        var client = Substitute.For<IOctopusEnergyClient>();
        var viewer = Substitute.For<IViewerService>();
        var accounts = Substitute.For<IAccountService>();
        client.Viewer.Returns(viewer);
        client.Accounts.Returns(accounts);

        viewer.GetViewerAsync(Arg.Any<CancellationToken>())
            .Returns(new ViewerDetail { AccountNumbers = ["A-123"] });

        var property = new AccountProperty
        {
            AddressLine1 = "10 Downing Street",
            Town = "London",
            Postcode = "SW1A 2AA",
            ElectricityMeterPoints = [],
            GasMeterPoints = [],
        };
        accounts.GetAsync("A-123", Arg.Any<CancellationToken>())
            .Returns(new Account
            {
                Number = "A-123",
                Properties = [property],
            });

        var integration = new OctopusEnergyIntegration(client);
        var result = await integration.GetAccountsAsync(CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("A-123", result.Value![0].AccountNumber);
        Assert.Equal("10 Downing Street, London, SW1A 2AA", result.Value[0].DisplayAddress);
    }

    [Fact]
    public async Task GetMetersAsync_MixedFuels_MapsEverydayFuelLabels()
    {
        var client = Substitute.For<IOctopusEnergyClient>();
        var accounts = Substitute.For<IAccountService>();
        client.Accounts.Returns(accounts);

        var agileCode = "E-1R-AGILE-23-02-27";
        var property = new AccountProperty
        {
            AddressLine1 = "1 High Street",
            Town = "Bristol",
            ElectricityMeterPoints =
            [
                new ElectricityMeterPoint
                {
                    Mpan = "111",
                    IsExport = false,
                    Meters = [new ElectricityMeter { SerialNumber = "E1" }],
                    Agreements =
                    [
                        new OctopusEnergy.Client.Models.Accounts.TariffAgreement
                        {
                            TariffCode = agileCode,
                            ValidFrom = DateTimeOffset.UtcNow.AddYears(-1),
                        },
                    ],
                },
                new ElectricityMeterPoint
                {
                    Mpan = "222",
                    IsExport = true,
                    Meters = [new ElectricityMeter { SerialNumber = "E2" }],
                    Agreements = [],
                },
            ],
            GasMeterPoints =
            [
                new GasMeterPoint
                {
                    Mprn = "333",
                    Meters = [new GasMeter { SerialNumber = "G1" }],
                    Agreements = [],
                },
            ],
        };

        accounts.GetAsync("A-1", Arg.Any<CancellationToken>())
            .Returns(new Account { Number = "A-1", Properties = [property] });

        var integration = new OctopusEnergyIntegration(client);
        var result = await integration.GetMetersAsync("A-1", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value!.Count);
        Assert.Contains(result.Value, m => m.MeterPointIdentifier == "111" && m.FuelLabel == "Electricity import" && m.CanCostAgileImport);
        Assert.Contains(result.Value, m => m.MeterPointIdentifier == "222" && m.FuelLabel == "Electricity export" && !m.IsSelectableForAgileCost);
        Assert.Contains(result.Value, m => m.MeterPointIdentifier == "333" && m.FuelLabel == "Gas");
        Assert.All(
            result.Value.Where(m => m.MeterPointIdentifier != "111"),
            m => Assert.False(m.CanCostAgileImport));
    }

    [Fact]
    public async Task GetElectricityMeterAsync_MultipleSerials_ReturnsWrongMeterKind()
    {
        var client = Substitute.For<IOctopusEnergyClient>();
        var accounts = Substitute.For<IAccountService>();
        client.Accounts.Returns(accounts);

        const string mpan = "111";
        var property = new AccountProperty
        {
            ElectricityMeterPoints =
            [
                new ElectricityMeterPoint
                {
                    Mpan = mpan,
                    IsExport = false,
                    Meters =
                    [
                        new ElectricityMeter { SerialNumber = "OLD" },
                        new ElectricityMeter { SerialNumber = "NEW" },
                    ],
                    Agreements = [],
                },
            ],
        };

        accounts.GetAsync("A-1", Arg.Any<CancellationToken>())
            .Returns(new Account { Number = "A-1", Properties = [property] });

        var integration = new OctopusEnergyIntegration(client);
        var result = await integration.GetElectricityMeterAsync("A-1", mpan, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(AgilePeriodCostErrorKind.WrongMeterKind, result.Error!.Kind);
    }

    [Fact]
    public async Task GetElectricityConsumptionAsync_DuplicateIntervalStart_ReturnsUnexpectedRetryable()
    {
        var client = Substitute.For<IOctopusEnergyClient>();
        var accounts = Substitute.For<IAccountService>();
        var consumptionService = Substitute.For<IConsumptionService>();
        client.Accounts.Returns(accounts);
        client.Consumption.Returns(consumptionService);

        const string mpan = "111";
        const string serial = "E1";
        var property = new AccountProperty
        {
            ElectricityMeterPoints =
            [
                new ElectricityMeterPoint
                {
                    Mpan = mpan,
                    IsExport = false,
                    Meters = [new ElectricityMeter { SerialNumber = serial }],
                    Agreements = [],
                },
            ],
        };

        accounts.GetAsync("A-1", Arg.Any<CancellationToken>())
            .Returns(new Account { Number = "A-1", Properties = [property] });

        var intervalStart = new DateTimeOffset(2024, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var interval = new ConsumptionInterval
        {
            IntervalStart = intervalStart,
            Consumption = 1m,
        };

        consumptionService
            .ListElectricityAsync(
                Arg.Any<ElectricityMeterPoint>(),
                serial,
                Arg.Any<ConsumptionListRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(DuplicateIntervals(interval));

        var integration = new OctopusEnergyIntegration(client);
        var period = new AnalysisPeriod(new DateOnly(2024, 6, 1), new DateOnly(2024, 6, 1));
        var result = await integration.GetElectricityConsumptionAsync(
            "A-1",
            mpan,
            serial,
            period,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(AgilePeriodCostErrorKind.Unexpected, result.Error!.Kind);
        Assert.True(result.Error.CanRetry);
    }

    private static async IAsyncEnumerable<ConsumptionInterval> DuplicateIntervals(ConsumptionInterval interval)
    {
        yield return interval;
        yield return interval;
        await Task.CompletedTask;
    }

    private static void AssertNeutralAccessCopy(string message)
    {
        Assert.DoesNotContain("API", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("key", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("token", message, StringComparison.OrdinalIgnoreCase);
    }
}
