using System.Text.Json;

namespace ArtificialAnts.Core;

public enum TrailKind { FoodTrail, NestTrail, DangerTrail }

public sealed record PheromoneConfig(
    int CellSize, double DangerAmount, double DepositCost, double DiffusionRate,
    double EvaporationRate, double FoodPerSecond, double NestPerSecond,
    double SensorAngle, double SensorDistance, bool SensorsEnabled, double Threshold, double TurnPerSecond)
{
    public void Validate()
    {
        if (CellSize is not (10 or 20 or 40))
            throw new JsonException("$.Pheromone.CellSize deve ser 10, 20 ou 40.");
        if (!(DiffusionRate is >= 0 and <= 1 && EvaporationRate is >= 0 and <= 1))
            throw new JsonException("$.Pheromone exige taxas de difusão e evaporação entre 0 e 1.");
        double[] amounts = [DangerAmount, DepositCost, FoodPerSecond, NestPerSecond, Threshold];
        if (amounts.Any(a => !(a is >= 0 and <= 10000)))
            throw new JsonException("$.Pheromone exige quantidades entre 0 e 10000.");
        if (!(SensorAngle is > 0 and <= Math.PI && SensorDistance is > 0 and <= 200 &&
            TurnPerSecond is > 0 and <= 20))
            throw new JsonException("$.Pheromone contém ângulo, alcance ou velocidade angular inválida.");
    }
}

public sealed record PheromoneFrame(int Columns, int Rows, string Heat, bool SensorsEnabled,
    long Deposits, int Following, double Food, double Nest, double Danger);
