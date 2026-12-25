using CyberAus.Trex.Web.ViewModels;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Web.Tests;

/// <summary>204-R01/R02 · T15/T16: W01 organisation state, website suggestion and validation
/// are proven before page work.</summary>
public sealed class OrganisationViewModelTests
{
    [Fact]
    public void EmailDomainIsDerivedAndWebsiteIsSuggestedFromIt()
    {
        var model = new OrganisationViewModel { OrganisationName = "Example Org", BusinessEmail = "admin@example.org" };
        model.EmailDomain.ShouldBe("example.org");
        model.SuggestedWebsite.ShouldBe("https://example.org");
        model.HasWebsite.ShouldBeFalse();
    }

    [Fact]
    public void AcceptingTheSuggestionSetsTheWebsite()
    {
        var model = new OrganisationViewModel { OrganisationName = "Example Org", BusinessEmail = "admin@example.org" };
        model.AcceptSuggestion();
        model.Website.ShouldBe("https://example.org");
        model.HasWebsite.ShouldBeTrue();
        model.WebsiteDomain.ShouldBe("example.org");
    }

    [Fact]
    public void WebsiteWithoutSchemeStillDerivesItsDomain()
    {
        var model = new OrganisationViewModel { Website = "example.org" };
        model.WebsiteDomain.ShouldBe("example.org");
    }

    [Fact]
    public void OrganisationWithoutWebsiteIsValidWhenNameAndEmailAreValid()
    {
        var model = new OrganisationViewModel
        {
            OrganisationName = "Example Org", BusinessEmail = "admin@example.org", HasWebsite = false,
        };
        model.IsValid.ShouldBeTrue();
        model.ValidationErrors.ShouldBeEmpty();
    }

    [Fact]
    public void InvalidEmailAndBlankNameProduceFieldErrors()
    {
        var model = new OrganisationViewModel { OrganisationName = " ", BusinessEmail = "not-an-email" };
        model.IsValid.ShouldBeFalse();
        model.ValidationErrors.Select(e => e.Field).ShouldContain("OrganisationName");
        model.ValidationErrors.Select(e => e.Field).ShouldContain("BusinessEmail");
    }

    [Fact]
    public void BusyStateBlocksValidationTransitions()
    {
        var model = new OrganisationViewModel
        {
            OrganisationName = "Example Org", BusinessEmail = "admin@example.org", IsBusy = true,
        };
        model.CanContinue.ShouldBeFalse();
    }
}
