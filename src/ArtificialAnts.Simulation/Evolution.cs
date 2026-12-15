using System.Collections.Immutable;
using ArtificialAnts.Core;

namespace ArtificialAnts.Simulation;

public sealed partial class SimulationEngine
{
    private double GeneticDraw(long tick, long id, uint purpose, uint index) =>
        (random.Draw(RandomStream.GeneticsRandom, tick, id, purpose, index) >> 11) / 9007199254740992d;

    private GeneticProfile Founder(long id, EvolutionConfig options)
    {
        var values = ImmutableArray.CreateBuilder<double>(options.Genes.Length);
        foreach (var g in options.Genes)
            values.Add(g.Min + GeneticDraw(0, id, 1, (uint)values.Count) * (g.Max - g.Min));
        return new(0, null, null, values.MoveToImmutable(), 0);
    }

    private GeneticProfile? Offspring(ImmutableArray<Ant>.Builder living, long tick, long id,
        EvolutionConfig options)
    {
        var pool = living.Where(a => a.Stage == LifeStage.Adult && a.Energy > 0).ToArray();
        if (pool.Length < 2) return null;

        // Partial Fisher-Yates samples distinct candidates. Random order resolves ties.
        Ant Select(int start, uint purpose)
        {
            int winner = start;
            for (int i = start; i < Math.Min(pool.Length, start + options.TournamentSize); i++)
            {
                int j = i + (int)(GeneticDraw(tick, id, purpose, (uint)i) * (pool.Length - i));
                (pool[i], pool[j]) = (pool[j], pool[i]);
                if (pool[i].Genetics!.Deliveries > pool[winner].Genetics!.Deliveries ||
                    (pool[i].Genetics!.Deliveries == pool[winner].Genetics!.Deliveries &&
                     pool[i].Energy > pool[winner].Energy)) winner = i;
            }
            (pool[start], pool[winner]) = (pool[winner], pool[start]);
            return pool[start];
        }

        var a = Select(0, 2);
        var b = Select(1, 3);
        var values = ImmutableArray.CreateBuilder<double>(options.Genes.Length);
        int mutations = 0;
        foreach (var gene in options.Genes)
        {
            uint index = (uint)values.Count;
            var parent = GeneticDraw(tick, id, 4, index) < .5 ? a : b;
            double value = parent.Genetics!.Values[(int)index];
            if (GeneticDraw(tick, id, 5, index) < gene.MutationRate)
            {
                var change = (2 * GeneticDraw(tick, id, 6, index) - 1) * options.MutationStep;
                var changed = Math.Clamp(value + change * (gene.Max - gene.Min), gene.Min, gene.Max);
                if (changed != value) mutations++;
                value = changed;
            }
            values.Add(value);
        }
        int generation = checked(1 + Math.Max(a.Genetics!.Generation, b.Genetics!.Generation));
        return new(generation, a.Id, b.Id, values.MoveToImmutable(), mutations);
    }

    private static void ValidateGenetics(WorldFrame frame, EvolutionConfig? options)
    {
        if (options == null)
        {
            if (frame.Evolution != null || frame.Ants.Any(a => a.Genetics != null))
                throw new InvalidDataException("Perfil genético inesperado.");
            return;
        }
        if (frame.Evolution is not { Generation: >= 0, MutationCount: >= 0 } state)
            throw new InvalidDataException("Estado evolutivo ausente ou inválido.");
        foreach (var ant in frame.Ants)
        {
            if (ant.Genetics is not { } g || g.Values.IsDefault || g.Values.Length != options.Genes.Length ||
                g.Generation < 0 || g.Generation > state.Generation || g.Deliveries < 0 ||
                g.Mutations < 0 || g.Mutations > options.Genes.Length ||
                (g.Generation == 0 ? g.ParentA != null || g.ParentB != null || g.Mutations != 0 :
                    g.ParentA is not > 0 || g.ParentB is not > 0 || g.ParentA == g.ParentB ||
                    g.ParentA >= ant.Id || g.ParentB >= ant.Id))
                throw new InvalidDataException("Perfil genético incompatível.");
            for (int i = 0; i < g.Values.Length; i++)
                if (!double.IsFinite(g.Values[i]) || g.Values[i] < options.Genes[i].Min || g.Values[i] > options.Genes[i].Max)
                    throw new InvalidDataException("Gene fora dos limites.");
        }
    }
}
