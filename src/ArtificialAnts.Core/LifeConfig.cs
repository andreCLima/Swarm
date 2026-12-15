using System.Text.Json;

namespace ArtificialAnts.Core;

public sealed record LifeConfig(
    int AdultMs, int AgedMs, double AgingRiskPerSecond, double BasalCost,
    int BirthCost, int BirthIntervalMs, double CarryCost, double DetectionRange,
    double FeedBelow, int JuvenileMs, double MaxEnergy, double MealEnergy,
    double MoveCost, double NestRange, double PickupRange, double StarvationRiskPerSecond)
{
    public void Validate()
    {
        if (JuvenileMs < 0 || AdultMs <= JuvenileMs || AgedMs <= AdultMs)
            throw new JsonException("$.Life exige 0 <= JuvenileMs < AdultMs < AgedMs.");
        if (BirthCost <= 0 || BirthIntervalMs <= 0)
            throw new JsonException("$.Life exige BirthCost e BirthIntervalMs positivos.");
        if (AgingRiskPerSecond is < 0 or > 1 || StarvationRiskPerSecond is < 0 or > 1)
            throw new JsonException("$.Life exige probabilidades entre 0 e 1.");
        if (PickupRange <= 0 || DetectionRange < PickupRange || NestRange <= 0)
            throw new JsonException("$.Life exige alcances positivos e DetectionRange >= PickupRange.");
        if (BasalCost < 0 || MoveCost < 0 || CarryCost < 0 || MealEnergy <= 0 ||
            FeedBelow <= 0 || MaxEnergy <= FeedBelow)
            throw new JsonException("$.Life contém custos ou limites de energia inválidos.");
    }

    public LifeStage StageAt(long ageMs) => ageMs < JuvenileMs ? LifeStage.Juvenile
        : ageMs < AdultMs ? LifeStage.Young
        : ageMs < AgedMs ? LifeStage.Adult : LifeStage.Aged;
}
