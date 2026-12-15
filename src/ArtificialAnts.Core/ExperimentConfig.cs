using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArtificialAnts.Core;

public sealed record ColonyConfig(int InitialFood, int NestCapacity);
public sealed record SimulationConfig(int InitialPopulation, ulong Seed, int TickDurationMs);

// Preserve ordinal property order at every level of schema v1.
public sealed record ExperimentConfig([property: JsonPropertyOrder(-3)] ColonyConfig Colony, int SchemaVersion, SimulationConfig Simulation)
{
    [JsonPropertyOrder(-2), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LifeConfig? Life { get; init; }

    [JsonPropertyOrder(-1), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PheromoneConfig? Pheromone { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public NeuralModel? Neural { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RewardConfig? Reward { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public EvolutionConfig? Evolution { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TransformerModel? Transformer { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HybridConfig? Hybrid { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PopulationMix? Mix { get; init; }

    private static readonly JsonSerializerOptions Options = new()
    {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    [JsonIgnore]
    public string CanonicalJson => JsonSerializer.Serialize(this, Options);

    [JsonIgnore]
    public string Hash => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(CanonicalJson)));

    public static ExperimentConfig Parse(string json, ulong? seed = null)
    {
        var config = JsonSerializer.Deserialize<ExperimentConfig>(json, Options)
            ?? throw new JsonException("Documento vazio em $.");
        if (config.SchemaVersion is < 1 or > 8 || (config.SchemaVersion >= 2) != (config.Life != null)
            || (config.SchemaVersion >= 3) != (config.Pheromone != null) ||
            (config.SchemaVersion == 8) != (config.Mix != null) ||
            (config.SchemaVersion == 7) != (config.Hybrid != null) ||
            (config.SchemaVersion >= 6) != (config.Transformer != null) ||
            (config.SchemaVersion is 4 or 5 or 7 or 8) != (config.Neural != null) ||
            (config.SchemaVersion >= 4) != (config.Reward != null) ||
            (config.SchemaVersion == 5) != (config.Evolution != null))
            throw new JsonException("$.SchemaVersion exige 1 para movimento, 2 com Life ou 3 com Life e Pheromone. Versão 4 adiciona Neural e Reward. Versão 5 exige também Evolution. Versão 6 exige Transformer e Reward sem Neural ou Evolution. Versões 7 e 8 exigem ambos os modelos, Reward e respectivamente Hybrid ou Mix.");
        config.Life?.Validate();
        config.Neural?.Validate();
        config.Transformer?.Validate();
        config.Hybrid?.Validate();
        config.Mix?.Validate(config.Simulation.InitialPopulation);
        config.Reward?.Validate();
        config.Evolution?.Validate();
        config.Pheromone?.Validate();
        if (config.Simulation.TickDurationMs <= 0)
            throw new JsonException("$.Simulation.TickDurationMs deve ser positivo.");
        if (config.Colony.InitialFood < 0)
            throw new JsonException("$.Colony.InitialFood deve ser não negativo.");
        if (config.Colony.NestCapacity < 0)
            throw new JsonException("$.Colony.NestCapacity deve ser não negativo.");
        if (config.Simulation.InitialPopulation < 0 ||
            config.Simulation.InitialPopulation > config.Colony.NestCapacity)
            throw new JsonException("$.Simulation.InitialPopulation deve estar entre zero e a capacidade do ninho.");

        return seed.HasValue
            ? config with { Simulation = config.Simulation with { Seed = seed.Value } }
            : config;
    }
}
