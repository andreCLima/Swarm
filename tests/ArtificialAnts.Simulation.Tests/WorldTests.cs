using ArtificialAnts.Core;
using Xunit;

namespace ArtificialAnts.Simulation.Tests;

public class WorldTests
{
    private static SimulationEngine Create(ulong seed = 123456, int population = 100) =>
        new(new ExperimentConfig(new(1000, 1000), 1, new(population, seed, 100)));

    [Fact]
    public void MatchesArchitectureTestVector() =>
        Assert.Equal(0x9F0B42F6F6E27D70UL, new SeededRandom(123456).Draw(RandomStream.FoodRandom, 0, 7, 1, 0));

    [Fact]
    public void ReplaysAllPositionsAndHeadingsRegardlessOfObservation()
    {
        var a = Create();
        var b = Create();
        var start = a.Frame;
        for (var i = 0; i < 500; i++)
        {
            a.Step();
            Assert.Equal(i + 1, a.Frame.Tick);
            b.Step();
        }
        Assert.Equal(0, start.Tick);
        Assert.Equal(50000, a.Frame.ElapsedMs);
        Assert.Equal(a.Frame.Ants.ToArray(), b.Frame.Ants.ToArray());
        Assert.NotEqual(start.Ants[0], a.Frame.Ants[0]);
        Assert.NotEqual(start.Ants[0], Create(9).Frame.Ants[0]);
        Assert.All(a.Frame.Ants, ant => Assert.True(
            SimulationEngine.CanMove(a.Frame.World, ant.Position, ant.Position)));
    }

    [Fact]
    public void RejectsCrossingEvenWithBothEndpointsOutsideRock()
    {
        var world = Create().Frame.World;
        var rock = world.Obstacles[0];
        var left = rock.Center with { X = rock.Center.X - rock.Radius - 1 };
        var right = rock.Center with { X = rock.Center.X + rock.Radius + 1 };
        Assert.False(SimulationEngine.CanMove(world, left, right));
        Assert.False(SimulationEngine.CanMove(world, left, new(-1, 0)));
        Assert.True(SimulationEngine.CanMove(world, new(0, 0), new(10, 0)));
    }

    [Fact]
    public void EmptyWorldHasAClock()
    {
        var engine = Create(population: 0);
        engine.Step();
        Assert.Empty(engine.Frame.Ants);
        Assert.Equal(100, engine.Frame.ElapsedMs);
        Assert.Throws<OverflowException>(() => SimulationEngine.ElapsedMs(long.MaxValue, 100));
    }
}
