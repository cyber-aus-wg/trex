using CyberAus.Trex.Web.ViewModels;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Web.Tests;

/// <summary>W02 service cards: counts derive from card states, and only ready services count
/// toward assessment readiness.</summary>
public sealed class InfrastructureViewModelTests
{
    private static InfrastructureViewModel WithServices(params (string Name, ServiceCardState State)[] services) =>
        new()
        {
            OrganisationName = "Example Org",
            Services = services.Select(s => new ServiceCardViewModel
            {
                Name = s.Name, State = s.State, Source = "fixture", Included = s.State == ServiceCardState.Ready,
            }).ToArray(),
        };

    [Fact]
    public void CountsDeriveFromCardStates()
    {
        var model = WithServices(
            ("Website", ServiceCardState.Ready), ("AWS", ServiceCardState.Suggested),
            ("Email", ServiceCardState.Optional), ("Backup", ServiceCardState.Unknown));
        model.ReadyCount.ShouldBe(1);
        model.SuggestedCount.ShouldBe(1);
        model.UnknownCount.ShouldBe(1);
    }

    [Fact]
    public void SuggestedServiceIsNotIncludedUntilConfirmed()
    {
        var model = WithServices(("AWS", ServiceCardState.Suggested));
        model.Services.Single().Included.ShouldBeFalse();
        model.Services.Single().Confirm();
        model.Services.Single().Included.ShouldBeTrue();
        model.Services.Single().State.ShouldBe(ServiceCardState.Ready);
    }

    [Fact]
    public void DeferringAnOptionalServiceKeepsItUnincluded()
    {
        var model = WithServices(("Email", ServiceCardState.Optional));
        model.Services.Single().Defer();
        model.Services.Single().Included.ShouldBeFalse();
        model.Services.Single().Deferred.ShouldBeTrue();
    }
}
