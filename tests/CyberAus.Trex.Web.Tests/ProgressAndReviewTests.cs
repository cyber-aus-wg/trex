using CyberAus.Trex;
using CyberAus.Trex.Web.ViewModels;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Web.Tests;

/// <summary>W03 and O01 state: acknowledgement, duplicate-start prevention, measurable
/// progress and terminal handling.</summary>
public sealed class ProgressAndReviewTests
{
    private static WizardState ReadyState()
    {
        var state = new WizardState
        {
            Scope = "www.example.org",
            AuthorisationAcknowledged = true,
        };
        state.Organisation.OrganisationName = "Example Org";
        state.Organisation.BusinessEmail = "admin@example.org";
        state.Organisation.HasWebsite = false;
        return state;
    }

    [Fact]
    public void StartRequiresAcknowledgementAndScope()
    {
        var state = ReadyState();
        state.AuthorisationAcknowledged = false;
        state.CanStart.ShouldBeFalse();
        state.AuthorisationAcknowledged = true;
        state.Scope = string.Empty;
        state.CanStart.ShouldBeFalse();
    }

    [Fact]
    public void DoubleStartIsPrevented()
    {
        var state = ReadyState();
        state.TryBeginStart().ShouldBeTrue();
        state.TryBeginStart().ShouldBeFalse("a second click while starting must not enqueue another run");
        state.FinishStart();
        state.TryBeginStart().ShouldBeTrue();
    }

    [Fact]
    public void ReviewListsUnconfirmedServicesAsWarnings()
    {
        var state = ReadyState();
        state.Infrastructure.Services = new[]
        {
            new ServiceCardViewModel { Name = "AWS", State = ServiceCardState.Suggested },
            new ServiceCardViewModel { Name = "Website", State = ServiceCardState.Ready },
        };
        new ReviewViewModel { State = state }.Warnings.ShouldContain(w => w.Contains("AWS"));
    }

    [Fact]
    public void ProgressViewModelShowsPercentageOnlyWhenMeasurable()
    {
        var model = new AssessmentProgressViewModel();
        model.Apply(new AssessmentProgress
        {
            AssessmentId = "run-1", Status = AssessmentStatus.InProgress, Progress = null,
            Elapsed = TimeSpan.FromSeconds(42),
        });
        model.ShowPercentage.ShouldBeFalse();
        model.Elapsed.ShouldBe(TimeSpan.FromSeconds(42));
        model.CanCancel.ShouldBeTrue();

        model.Apply(new AssessmentProgress
        {
            AssessmentId = "run-1", Status = AssessmentStatus.Completed, Progress = 100,
            Groups = new() { new AssessmentGroup { Name = "web", Status = ExecutionStatus.Completed } },
        });
        model.ShowPercentage.ShouldBeTrue();
        model.CompletedGroups.ShouldBe(1);
        model.IsTerminal.ShouldBeTrue();
        model.CanCancel.ShouldBeFalse();
    }

    [Fact]
    public void OverviewKeepsSeveritySeparateFromCoverage()
    {
        var model = new OverviewViewModel
        {
            SeverityCounts = new Dictionary<string, int> { ["critical"] = 1, ["high"] = 21 },
            CompleteGroups = 3, TotalGroups = 5,
        };
        model.SeverityCount("high").ShouldBe(21);
        model.SeverityCount("medium").ShouldBe(0);
        model.CoverageLabel.ShouldBe("3 of 5 groups complete");
    }
}
