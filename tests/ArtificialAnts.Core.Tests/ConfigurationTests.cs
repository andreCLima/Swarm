using System.Text.Json;
using Xunit;

namespace ArtificialAnts.Core.Tests;

public class ConfigurationTests
{
    private const string Valid = """
        {"SchemaVersion":1,"Simulation":{"TickDurationMs":100,"InitialPopulation":2,"Seed":42},
         "Colony":{"InitialFood":0,"NestCapacity":2}}
        """;

    [Theory]
    [InlineData("SchemaVersion\":1", "SchemaVersion\":2", "SchemaVersion")]
    [InlineData("100", "0", "TickDurationMs")]
    [InlineData("Population\":2", "Population\":-1", "InitialPopulation")]
    [InlineData("Capacity\":2", "Capacity\":1", "InitialPopulation")]
    [InlineData("Capacity\":2", "Capacity\":-1", "NestCapacity")]
    [InlineData("Food\":0", "Food\":-1", "InitialFood")]
    [InlineData("42", "-1", "Seed")]
    [InlineData("Seed", "Sead", "Sead")]
    [InlineData("42", "42,\"Seed\":43", "Seed")]
    [InlineData(",\"Seed\":42", "", "Seed")]
    public void RejectsInvalidFields(string original, string replacement, string field)
    {
        var error = Assert.Throws<JsonException>(() =>
            ExperimentConfig.Parse(Valid.Replace(original, replacement)));
        Assert.Contains(field, error.Message);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{")]
    [InlineData("""{"SchemaVersion":1,"Colony":null,"Simulation":null}""")]
    public void RejectsIncompleteDocuments(string json) =>
        Assert.Throws<JsonException>(() => ExperimentConfig.Parse(json));

    [Fact]
    public void EffectiveSeedDeterminesHashRegardlessOfPropertyOrder()
    {
        var original = ExperimentConfig.Parse(Valid);
        var changed = ExperimentConfig.Parse(Valid, 0);
        Assert.NotEqual(original.Hash, changed.Hash);
        Assert.Equal(0UL, changed.Simulation.Seed);
        Assert.Equal(changed.Hash, ExperimentConfig.Parse(Valid.Replace("42", "0")).Hash);
        Assert.Equal(changed, ExperimentConfig.Parse(changed.CanonicalJson));
        Assert.StartsWith("{\"Colony\":", changed.CanonicalJson);
    }

    [Fact]
    public void SampleLoadsWithExpectedSeed()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "foundation.json"));
        var config = ExperimentConfig.Parse(json);
        Assert.Equal(123456UL, config.Simulation.Seed);
        Assert.Equal("5E9F0673C45186E42440AB86135C2AD1DDDC4B90DC82DEBC61E857F9A7F2AF3E", config.Hash);
    }

    [Fact]
    public void CoreHasNoProjectOrPackageDependencies()
    {
        var dependencies = typeof(ExperimentConfig).Assembly.GetReferencedAssemblies();
        Assert.All(dependencies, assembly => Assert.StartsWith("System.", assembly.Name));
        var project = System.Xml.Linq.XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Core.csproj"));
        Assert.DoesNotContain(project.Descendants(), element =>
            element.Name.LocalName is "PackageReference" or "ProjectReference" or "FrameworkReference");
    }
}
