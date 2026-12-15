using System.Collections.Immutable;
using System.Text.Json;

namespace ArtificialAnts.Core;

public enum Trait
{
    Exploration, FoodPreference, PheromoneSensitivity, Speed, EnergyEfficiency,
    MemoryCapacity, RiskTolerance, Sociality, Persistence, SensorRange
}

public sealed record GeneSpec(string Name, double Min, double Max, double MutationRate);

public sealed record EvolutionConfig(int TournamentSize, double MutationStep, ImmutableArray<GeneSpec> Genes)
{
    public void Validate()
    {
        var traits = Enum.GetNames<Trait>();
        if (TournamentSize is < 1 or > 100 || !double.IsFinite(MutationStep) || MutationStep is < 0 or > 1 ||
            Genes.IsDefault || Genes.Length != traits.Length)
            throw new JsonException("$.Evolution exige torneio de 1 a 100, passo de 0 a 1 e dez genes.");
        for (int i = 0; i < traits.Length; i++)
        {
            var g = Genes[i];
            if (g == null || g.Name != traits[i] || !double.IsFinite(g.Min + g.Max + g.MutationRate) ||
                g.Min < .5 || g.Max > 1.5 || g.Max <= g.Min || g.MutationRate is < 0 or > 1)
                throw new JsonException($"$.Evolution.Genes[{i}] exige {traits[i]}, 0,5 ≤ Min < Max ≤ 1,5 e taxa de 0 a 1.");
        }
    }
}

public sealed record GeneticProfile(int Generation, long? ParentA, long? ParentB,
    ImmutableArray<double> Values, int Mutations, int Deliveries = 0)
{
    public double this[Trait trait] => Values[(int)trait];
}

public sealed record EvolutionState(int Generation, long MutationCount);
