using System.Reflection;
using System.Text.RegularExpressions;

namespace ReviewPlatform.UnitTests.Architecture;

public sealed class LayerDependencyTests
{
    [Fact]
    public void Application_DoesNotReference_ApiOrInfrastructure()
    {
        var references = typeof(ReviewPlatform.Application.Messaging.ISender).Assembly
            .GetReferencedAssemblies().Select(x => x.Name).ToArray();

        Assert.DoesNotContain("ReviewPlatform.Api", references);
        Assert.DoesNotContain("ReviewPlatform.Infrastructure", references);
    }

    [Fact]
    public void Domain_HasNoProjectDependencies()
    {
        var projectReferences = typeof(ReviewPlatform.Domain.Common.Entity).Assembly
            .GetReferencedAssemblies()
            .Where(x => x.Name?.StartsWith("ReviewPlatform.", StringComparison.Ordinal) == true)
            .Select(x => x.Name)
            .ToArray();

        Assert.Empty(projectReferences);
    }

    [Fact]
    public void Endpoints_DoNotContain_DataAccessOrIdentityImplementationDetails()
    {
        var root = FindSolutionRoot();
        var endpointDirectory = Path.Combine(root, "src", "ReviewPlatform.Api", "Endpoints");
        var forbidden = new[]
        {
            "ApplicationDbContext", "SaveChangesAsync", "BeginTransactionAsync",
            "UserManager<", "SignInManager<", "RoleManager<",
            "using Microsoft.EntityFrameworkCore", "using ReviewPlatform.Infrastructure"
        };

        var violations = Directory.EnumerateFiles(endpointDirectory, "*.cs")
            .SelectMany(file => forbidden.Where(token => File.ReadAllText(file).Contains(token,
                    StringComparison.Ordinal))
                .Select(token => $"{Path.GetFileName(file)} contains '{token}'"))
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void ApplicationSource_DoesNotDependOn_ApiInfrastructureOrEfCore()
    {
        var root = FindSolutionRoot();
        var applicationDirectory = Path.Combine(root, "src", "ReviewPlatform.Application");
        var forbidden = new[]
        {
            "using ReviewPlatform.Api", "using ReviewPlatform.Infrastructure",
            "using Microsoft.EntityFrameworkCore", "using Microsoft.AspNetCore.Identity"
        };
        var violations = Directory.EnumerateFiles(applicationDirectory, "*.cs",
                SearchOption.AllDirectories)
            .SelectMany(file => forbidden.Where(token => File.ReadAllText(file).Contains(token,
                    StringComparison.Ordinal))
                .Select(token => $"{Path.GetRelativePath(root, file)} contains '{token}'"))
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void EveryApplicationRequestHandler_IsRegisteredInCompositionRoot()
    {
        var root = FindSolutionRoot();
        var featureDirectory = Path.Combine(root, "src", "ReviewPlatform.Application", "Features");
        var registrationFile = File.ReadAllText(Path.Combine(root, "src",
            "ReviewPlatform.Infrastructure", "DependencyInjection.cs"));
        var handlerPattern = new Regex(@"\bclass\s+(\w+)\s*\([^)]*\)?\s*\r?\n?\s*:\s*IRequestHandler<",
            RegexOptions.CultureInvariant);
        var handlers = Directory.EnumerateFiles(featureDirectory, "*.cs", SearchOption.AllDirectories)
            .SelectMany(file => handlerPattern.Matches(File.ReadAllText(file)).Select(match =>
                match.Groups[1].Value)).Distinct().Order().ToArray();
        var missing = handlers.Where(handler => !registrationFile.Contains(handler,
            StringComparison.Ordinal)).ToArray();

        Assert.NotEmpty(handlers);
        Assert.Empty(missing);
    }

    private static string FindSolutionRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName,
                   "ReviewPlatform.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException(
            "ReviewPlatform solution root could not be found.");
    }
}
