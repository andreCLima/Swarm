using System.Text.Json;

namespace ArtificialAnts.Core;

public sealed record HybridConfig(int PlanningIntervalTicks, float PlanBias)
{
    public void Validate()
    {
        if (PlanningIntervalTicks < 1 || !float.IsFinite(PlanBias) || PlanBias <= 0)
            throw new JsonException("$.Hybrid exige intervalo e bônus de planejamento positivos.");
    }
}

public sealed record PopulationMix(int Rules, int Neural, int Transformer)
{
    public void Validate(int population)
    {
        if (Rules <= 0 || Neural <= 0 || Transformer <= 0 || (long)Rules + Neural + Transformer != population)
            throw new JsonException("$.Mix exige três grupos positivos cuja soma seja a população inicial.");
    }

    public ControllerKind Controller(long id)
    {
        long index = (id - 1) % ((long)Rules + Neural + Transformer);
        return index < Rules ? ControllerKind.Rules :
            index < Rules + Neural ? ControllerKind.Neural : ControllerKind.Transformer;
    }
}

public enum ControllerKind { Rules, Neural, Transformer }

public readonly record struct StrategyPlan(long Tick, ActionKind Objective);
