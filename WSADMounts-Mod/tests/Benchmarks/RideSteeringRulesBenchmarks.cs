using BenchmarkDotNet.Attributes;
using WSADMounts.Features.Riding.Domain;

namespace WSADMounts.Tests.Benchmarks;

/// <summary>
///     The steering rule runs every control tick of the rider (PROJECT_RULES 30: hot path). One case per branch family;
///     inputs live in fields so the JIT cannot fold them; every method returns a value of its result (RideCommand is
///     internal, a public benchmark cannot return it). Comparison axis: builds (before / after a change of
///     RideSteeringRules).
///     Runs: every frame
/// </summary>
[MemoryDiagnoser]
public class RideSteeringRulesBenchmarks
{
    private RideInput _back;
    private RideInput _forward;
    private RideInput _idle;

    [GlobalSetup]
    public void Setup()
    {
        _forward = new RideInput(new RideVector(0.7f, 0.7f), new RideVector(0.6f, 0.8f), false, false, false, false);
        _back = new RideInput(new RideVector(0f, -1f), new RideVector(0.6f, 0.8f), false, false, false, false);
        _idle = new RideInput(new RideVector(0f, 0f), new RideVector(0.6f, 0.8f), false, false, false, false);
    }

    [Benchmark(Baseline = true)]
    public float Forward()
    {
        return RideSteeringRules.Decide(_forward).MoveX;
    }

    [Benchmark]
    public float BackStep()
    {
        return RideSteeringRules.Decide(_back).MoveX;
    }

    [Benchmark]
    public float NoInput()
    {
        return RideSteeringRules.Decide(_idle).MoveX;
    }
}
