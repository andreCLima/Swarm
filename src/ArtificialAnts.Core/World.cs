using System.Collections.Immutable;

namespace ArtificialAnts.Core;

public readonly record struct Position(double X, double Y);
public enum LifeStage { Juvenile, Young, Adult, Aged }
public readonly record struct Ant(long Id, Position Position, double Rotation)
{
    public long AgeMs { get; init; }
    public double Energy { get; init; }
    public bool CarryingFood { get; init; }
    public LifeStage Stage { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public GeneticProfile? Genetics { get; init; }
}
public sealed record Nest(Position Position, int FoodStore);
public sealed record FoodSource(int Id, Position Position, int Quantity);
public sealed record Obstacle(Position Center, double Radius);
public sealed record World(double Width, double Height, Nest Nest,
    ImmutableArray<FoodSource> Food, ImmutableArray<Obstacle> Obstacles)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public MapDefinition? Map { get; init; }
    public Terrain TerrainAt(Position p) => Map?.At(p) ?? new Terrain(1, 1);
}
public sealed record ColonyTotals(long Births = 0, long Deaths = 0, long Collected = 0,
    long Delivered = 0, long Consumed = 0, long Lost = 0);
public readonly record struct LifeEvent(long Tick, long AntId, string Kind)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TrailKind? Channel { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Detail { get; init; }
}
public sealed record WorldFrame(long Tick, long ElapsedMs, World World, ImmutableArray<Ant> Ants)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public PheromoneFrame? Pheromones { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public EvolutionState? Evolution { get; init; }
    public ColonyTotals Totals { get; init; } = new();
    public ImmutableArray<LifeEvent> Events { get; init; } = [];
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ImmutableArray<Intent>? Decisions { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ImmutableArray<AgentReward>? Rewards { get; init; }
}

public enum RandomStream { WorldRandom, GeneticsRandom, BrainRandom, FoodRandom, EventRandom }

public interface IRandomSource
{
    ulong Draw(RandomStream stream, long tick, long entityId, uint purpose, uint drawIndex);
}
