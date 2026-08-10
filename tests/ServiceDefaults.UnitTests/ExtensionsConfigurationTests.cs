using NUnit.Framework;
using Shouldly;

namespace CleanArchitecture.ServiceDefaults.UnitTests;

/// <summary>
/// Tests that verify the ServiceDefaults configuration includes EF Core OpenTelemetry instrumentation.
/// These tests inspect the source files to ensure the required configuration is present.
/// </summary>
[TestFixture]
public class ExtensionsConfigurationTests
{
    private static readonly string RepoRoot = GetRepoRoot();
    private static readonly string ExtensionsFilePath = Path.Combine(RepoRoot, "src", "ServiceDefaults", "Extensions.cs");
    private static readonly string ProjectFilePath = Path.Combine(RepoRoot, "src", "ServiceDefaults", "ServiceDefaults.csproj");

    private static string GetRepoRoot()
    {
        // Walk up from the test assembly location to find the repo root
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CleanArchitecture.slnx")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new InvalidOperationException("Could not find repo root");
    }

    [Test]
    public void Extensions_cs_ShouldExist()
    {
        File.Exists(ExtensionsFilePath).ShouldBeTrue($"Expected file to exist at: {ExtensionsFilePath}");
    }

    [Test]
    public void ServiceDefaults_csproj_ShouldExist()
    {
        File.Exists(ProjectFilePath).ShouldBeTrue($"Expected file to exist at: {ProjectFilePath}");
    }

    [Test]
    public void Extensions_cs_ShouldContainAddEntityFrameworkCoreInstrumentation()
    {
        var content = File.ReadAllText(ExtensionsFilePath);
        Assert.That(content, Does.Contain("AddEntityFrameworkCoreInstrumentation"),
            "Extensions.cs should call AddEntityFrameworkCoreInstrumentation() in the tracing configuration");
    }

    [Test]
    public void Extensions_cs_ShouldSetDbStatementForTextToFalse()
    {
        var content = File.ReadAllText(ExtensionsFilePath);
        Assert.That(content, Does.Contain("SetDbStatementForText = false"),
            "Extensions.cs should set SetDbStatementForText = false to avoid logging PII in query text");
    }

    [Test]
    public void Extensions_cs_ShouldCallAddMeterForEntityFrameworkCore()
    {
        var content = File.ReadAllText(ExtensionsFilePath);
        Assert.That(content, Does.Contain("AddMeter(\"Microsoft.EntityFrameworkCore\")"),
            "Extensions.cs should call AddMeter(\"Microsoft.EntityFrameworkCore\") in the metrics configuration");
    }

    [Test]
    public void ServiceDefaults_csproj_ShouldReferenceEntityFrameworkCoreInstrumentationPackage()
    {
        var content = File.ReadAllText(ProjectFilePath);
        Assert.That(content, Does.Contain("OpenTelemetry.Instrumentation.EntityFrameworkCore"),
            "ServiceDefaults.csproj should include a PackageReference for OpenTelemetry.Instrumentation.EntityFrameworkCore");
    }

    [Test]
    public void Directory_Packages_props_ShouldContainEntityFrameworkCoreInstrumentationVersion()
    {
        var packagesPropsPath = Path.Combine(RepoRoot, "Directory.Packages.props");
        File.Exists(packagesPropsPath).ShouldBeTrue();
        var content = File.ReadAllText(packagesPropsPath);
        Assert.That(content, Does.Contain("OpenTelemetry.Instrumentation.EntityFrameworkCore"),
            "Directory.Packages.props should define a PackageVersion for OpenTelemetry.Instrumentation.EntityFrameworkCore");
    }
}
