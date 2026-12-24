using System;
using System.IO;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Tests;

/// <summary>
/// Tests for Configuration, ToolConfiguration, ToolExecution construction, validation and serialisation.
/// </summary>
public class ConfigurationTests
{
    #region Organisation

    [Fact]
    public void Organisation_ValidEmail_IsValid()
    {
        var org = new Organisation
        {
            Name = "Test Org",
            BusinessEmail = "admin@test.org"
        };

        org.IsValid.ShouldBeTrue();
        org.EmailDomain.ShouldBe("test.org");
    }

    [Fact]
    public void Organisation_WithWebsite_IsValid()
    {
        var org = new Organisation
        {
            Name = "Test Org",
            BusinessEmail = "admin@test.org",
            Website = "https://test.org"
        };

        org.IsValid.ShouldBeTrue();
        org.HasWebsite.ShouldBeTrue();
        org.WebsiteDomain.ShouldBe("test.org");
    }

    [Fact]
    public void Organisation_WithoutWebsite_IsValid()
    {
        var org = new Organisation
        {
            Name = "Test Org",
            BusinessEmail = "admin@test.org"
        };

        org.IsValid.ShouldBeTrue();
        org.HasWebsite.ShouldBeFalse();
        org.WebsiteDomain.ShouldBeNull();
    }

    [Fact]
    public void Organisation_WebsiteWithoutScheme_IsValid()
    {
        var org = new Organisation
        {
            Name = "Test Org",
            BusinessEmail = "admin@test.org",
            Website = "test.org"
        };

        org.IsValid.ShouldBeTrue();
        org.HasWebsite.ShouldBeTrue();
        org.WebsiteDomain.ShouldBe("test.org");
    }

    [Fact]
    public void Organisation_EmptyName_IsNotValid()
    {
        var org = new Organisation
        {
            Name = "",
            BusinessEmail = "admin@test.org"
        };

        org.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Organisation_InvalidEmail_IsNotValid()
    {
        var org = new Organisation
        {
            Name = "Test Org",
            BusinessEmail = "not-an-email"
        };

        org.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Organisation_EmptyEmail_IsNotValid()
    {
        var org = new Organisation
        {
            Name = "Test Org",
            BusinessEmail = ""
        };

        org.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Organisation_NullName_IsNotValid()
    {
        var org = new Organisation
        {
            Name = null!,
            BusinessEmail = "admin@test.org"
        };

        org.IsValid.ShouldBeFalse();
    }

    #endregion

    #region Configuration

    [Fact]
    public void Configuration_Valid_IsValid()
    {
        var config = new Configuration
        {
            Organisation = new Organisation
            {
                Name = "Test Org",
                BusinessEmail = "admin@test.org"
            },
            Infrastructure = new Infrastructure
            {
                Scope = "Internal network"
            }
        };

        config.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Configuration_WithServices_IsValid()
    {
        var config = new Configuration
        {
            Organisation = new Organisation
            {
                Name = "Test Org",
                BusinessEmail = "admin@test.org"
            },
            Infrastructure = new Infrastructure
            {
                Scope = "Internal network",
                Services = new List<ServiceConfiguration>
                {
                    new() { Name = "Service 1", IsEnabled = true },
                    new() { Name = "Service 2", IsEnabled = false }
                }
            }
        };

        config.IsValid.ShouldBeTrue();
        config.Infrastructure.Services.Count.ShouldBe(2);
    }

    [Fact]
    public void Configuration_EmptyScope_IsNotValid()
    {
        var config = new Configuration
        {
            Organisation = new Organisation
            {
                Name = "Test Org",
                BusinessEmail = "admin@test.org"
            },
            Infrastructure = new Infrastructure
            {
                Scope = ""
            }
        };

        config.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Configuration_NullOrganisation_IsNotValid()
    {
        var config = new Configuration
        {
            Organisation = null!,
            Infrastructure = new Infrastructure
            {
                Scope = "Internal network"
            }
        };

        config.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Configuration_WithToolConfigurations_IsValid()
    {
        var config = new Configuration
        {
            Organisation = new Organisation
            {
                Name = "Test Org",
                BusinessEmail = "admin@test.org"
            },
            Infrastructure = new Infrastructure
            {
                Scope = "Internal network"
            },
            ToolConfigurations = new Dictionary<string, ToolConfiguration>
            {
                ["trivy"] = new ToolConfiguration
                {
                    Name = "Trivy",
                    IsEnabled = true,
                    IsInstalled = true,
                    IsConfigured = true
                }
            }
        };

        config.IsValid.ShouldBeTrue();
        config.ToolConfigurations.Count.ShouldBe(1);
    }

    #endregion

    #region ToolConfiguration

    [Fact]
    public void ToolConfiguration_Valid_IsValid()
    {
        var toolConfig = new ToolConfiguration
        {
            Name = "Trivy",
            IsEnabled = true,
            IsInstalled = true,
            IsConfigured = true
        };

        toolConfig.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void ToolConfiguration_EmptyName_IsNotValid()
    {
        var toolConfig = new ToolConfiguration
        {
            Name = "",
            IsEnabled = true,
            IsInstalled = true,
            IsConfigured = true
        };

        toolConfig.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void ToolConfiguration_Disabled_IsValid()
    {
        var toolConfig = new ToolConfiguration
        {
            Name = "Trivy",
            IsEnabled = false,
            IsInstalled = false,
            IsConfigured = false
        };

        toolConfig.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void ToolConfiguration_NotInstalled_IsNotValid()
    {
        var toolConfig = new ToolConfiguration
        {
            Name = "Trivy",
            IsEnabled = true,
            IsInstalled = false,
            IsConfigured = false
        };

        toolConfig.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void ToolConfiguration_NotConfigured_IsNotValid()
    {
        var toolConfig = new ToolConfiguration
        {
            Name = "Trivy",
            IsEnabled = true,
            IsInstalled = true,
            IsConfigured = false
        };

        toolConfig.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void ToolConfiguration_WithSettings_IsValid()
    {
        var toolConfig = new ToolConfiguration
        {
            Name = "Trivy",
            IsEnabled = true,
            IsInstalled = true,
            IsConfigured = true,
            Settings = new Dictionary<string, string>
            {
                ["severity"] = "high",
                ["scope"] = "all"
            }
        };

        toolConfig.IsValid.ShouldBeTrue();
        toolConfig.Settings.Count.ShouldBe(2);
    }

    #endregion

    #region ToolExecution

    [Fact]
    public void ToolExecution_Valid_IsValid()
    {
        var execution = new ToolExecution
        {
            ToolName = "Trivy",
            Status = ExecutionStatus.Completed,
            Output = "Test output",
            Outcome = "Success",
            EndTime = DateTimeOffset.UtcNow
        };

        execution.IsValid.ShouldBeTrue();
        execution.Elapsed.ShouldBeGreaterThan(TimeSpan.Zero);
    }

    [Fact]
    public void ToolExecution_EmptyToolName_IsNotValid()
    {
        var execution = new ToolExecution
        {
            ToolName = "",
            Status = ExecutionStatus.Completed,
            Output = "Test output",
            Outcome = "Success"
        };

        execution.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void ToolExecution_FailedWithOutput_IsValid()
    {
        var execution = new ToolExecution
        {
            ToolName = "Trivy",
            Status = ExecutionStatus.Failed,
            Output = "Error output",
            Outcome = "Failure"
        };

        execution.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void ToolExecution_FailedWithoutOutput_IsNotValid()
    {
        var execution = new ToolExecution
        {
            ToolName = "Trivy",
            Status = ExecutionStatus.Failed,
            Output = "",
            Outcome = "Failure"
        };

        execution.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void ToolExecution_WithErrors_IsValid()
    {
        var execution = new ToolExecution
        {
            ToolName = "Trivy",
            Status = ExecutionStatus.Failed,
            Output = "Error output",
            Outcome = "Failure",
            Errors = new List<string> { "Error 1", "Error 2" }
        };

        execution.IsValid.ShouldBeTrue();
        execution.Errors.Count.ShouldBe(2);
    }

    #endregion

    #region Serialisation

    [Fact]
    public void Configuration_SerialisesAndDeserialises()
    {
        var config = new Configuration
        {
            Organisation = new Organisation
            {
                Name = "Test Org",
                BusinessEmail = "admin@test.org",
                Website = "https://test.org"
            },
            Infrastructure = new Infrastructure
            {
                Scope = "Internal network",
                Services = new List<ServiceConfiguration>
                {
                    new() { Name = "Service 1", IsEnabled = true }
                }
            }
        };

        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        var deserialized = JsonSerializer.Deserialize<Configuration>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        deserialized.ShouldNotBeNull();
        deserialized.Organisation.Name.ShouldBe("Test Org");
        deserialized.Organisation.BusinessEmail.ShouldBe("admin@test.org");
        deserialized.Organisation.Website.ShouldBe("https://test.org");
        deserialized.Infrastructure.Scope.ShouldBe("Internal network");
        deserialized.Infrastructure.Services.Count.ShouldBe(1);
    }

    [Fact]
    public void ToolConfiguration_SerialisesAndDeserialises()
    {
        var toolConfig = new ToolConfiguration
        {
            Name = "Trivy",
            IsEnabled = true,
            IsInstalled = true,
            IsConfigured = true,
            Settings = new Dictionary<string, string>
            {
                ["severity"] = "high"
            }
        };

        var json = JsonSerializer.Serialize(toolConfig, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        var deserialized = JsonSerializer.Deserialize<ToolConfiguration>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        deserialized.ShouldNotBeNull();
        deserialized.Name.ShouldBe("Trivy");
        deserialized.IsEnabled.ShouldBeTrue();
        deserialized.IsInstalled.ShouldBeTrue();
        deserialized.IsConfigured.ShouldBeTrue();
        deserialized.Settings.Count.ShouldBe(1);
    }

    [Fact]
    public void ToolExecution_SerialisesAndDeserialises()
    {
        var execution = new ToolExecution
        {
            ToolName = "Trivy",
            Status = ExecutionStatus.Completed,
            Output = "Test output",
            Outcome = "Success",
            Errors = new List<string> { "Error 1" }
        };

        var json = JsonSerializer.Serialize(execution, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        var deserialized = JsonSerializer.Deserialize<ToolExecution>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        deserialized.ShouldNotBeNull();
        deserialized.ToolName.ShouldBe("Trivy");
        deserialized.Status.ShouldBe(ExecutionStatus.Completed);
        deserialized.Output.ShouldBe("Test output");
        deserialized.Outcome.ShouldBe("Success");
        deserialized.Errors.Count.ShouldBe(1);
    }

    #endregion

    #region Invalid Combinations

    [Fact]
    public void Configuration_WithInvalidOrganisation_IsNotValid()
    {
        var config = new Configuration
        {
            Organisation = new Organisation
            {
                Name = "",
                BusinessEmail = "invalid"
            },
            Infrastructure = new Infrastructure
            {
                Scope = "Internal network"
            }
        };

        config.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Configuration_WithInvalidToolConfiguration_IsNotValid()
    {
        var config = new Configuration
        {
            Organisation = new Organisation
            {
                Name = "Test Org",
                BusinessEmail = "admin@test.org"
            },
            Infrastructure = new Infrastructure
            {
                Scope = "Internal network"
            },
            ToolConfigurations = new Dictionary<string, ToolConfiguration>
            {
                ["trivy"] = new ToolConfiguration
                {
                    Name = "",
                    IsEnabled = true,
                    IsInstalled = false,
                    IsConfigured = false
                }
            }
        };

        config.IsValid.ShouldBeFalse();
    }

    #endregion
}
