// RideFactors.cs - the ride-feel factors (dev Tunables) and whether the faster sprint is on

using System;
using System.Collections.Generic;
using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     The ride-feel factors (dev Tunables, D-037) and whether the faster sprint is on; equal factors = nothing to
///     re-apply.
/// </summary>
internal readonly struct RideFactors : IEquatable<RideFactors>
{
    internal RideFactors(float sprintSpeed, float sprintStamina, float acceleration, float turn, float jump,
        bool sprintOn)
    {
        SprintSpeed = sprintSpeed;
        SprintStamina = sprintStamina;
        Acceleration = acceleration;
        Turn = turn;
        Jump = jump;
        SprintOn = sprintOn;

        if (RuleLog.Due("RideFactors.ctor", LogPace.Often))
        {
            RuleLog.Verbose(
                $"RideFactors: sprintSpeed={sprintSpeed}, sprintStamina={sprintStamina}, " +
                $"acceleration={acceleration}, turn={turn}, jump={jump}, sprintOn={sprintOn} (one sample every 2 " +
                $"s)");
        }
    }

    /// <summary>Run speed x this factor while ridden.</summary>
    internal float SprintSpeed { get; }

    /// <summary>Saddle run stamina drain x this factor while ridden.</summary>
    internal float SprintStamina { get; }

    /// <summary>Acceleration x this factor while ridden.</summary>
    internal float Acceleration { get; }

    /// <summary>Walk and run turn rates x this factor while ridden.</summary>
    internal float Turn { get; }

    /// <summary>Jump force x this factor while ridden (D-039; the height grows with its square).</summary>
    internal float Jump { get; }

    /// <summary>
    ///     [General] Enable Mount Sprint (off: the mount does not run at all, so the run values are left as they are).
    /// </summary>
    internal bool SprintOn { get; }

    /// <summary>Same factors (the applied values need no update).</summary>
    internal bool SameAs(RideFactors other)
    {
        bool speeds = Near(SprintSpeed, other.SprintSpeed) && Near(SprintStamina, other.SprintStamina) &&
                      Near(Acceleration, other.Acceleration);
        bool others = Near(Turn, other.Turn) && Near(Jump, other.Jump) && SprintOn == other.SprintOn;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RideFactors.SameAs", LogPace.Often, $"RideFactors.SameAs(other={other})");
        }

        return speeds && others;
    }

    // A range, not exact float equality (Sonar S1244): factors closer than this are the same setting. Stryker disable
    // once Equality : a difference of exactly 0.00001 is neither a real setting change nor reachable from the config
    // (steps are 0.01 or more)
    private static bool Near(float a, float b)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RideFactors.Near", LogPace.Often, $"RideFactors.Near(a={a}, b={b})");
        }

        {
            bool returnedAt63 = Math.Abs(a - b) < 0.00001f;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("RideFactors.Near:63", LogPace.Often,
                    $"RideFactors.Near: returns {returnedAt63} (line 63)");
            }

            return returnedAt63;
        }
    }

    /// <summary>Same values in every field (value equality).</summary>
    public bool Equals(RideFactors other)
    {
        bool same = EqualityComparer<float>.Default.Equals(SprintSpeed, other.SprintSpeed) &&
                    EqualityComparer<float>.Default.Equals(SprintStamina, other.SprintStamina) &&
                    EqualityComparer<float>.Default.Equals(Acceleration, other.Acceleration) &&
                    EqualityComparer<float>.Default.Equals(Turn, other.Turn) &&
                    EqualityComparer<float>.Default.Equals(Jump, other.Jump) &&
                    EqualityComparer<bool>.Default.Equals(SprintOn, other.SprintOn);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RideFactors.Equals", LogPace.Often,
                $"RideFactors.Equals: {same} (this={this}, other={other})");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is RideFactors other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RideFactors.Equals(object)", LogPace.Often,
                $"RideFactors.Equals(object): {same} (obj={obj})");
        }

        return same;
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(SprintSpeed);
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(SprintStamina);
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(Acceleration);
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(Turn);
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(Jump);
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(SprintOn);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("RideFactors.GetHashCode", LogPace.Often,
                    $"RideFactors.GetHashCode: {hash} (this={this})");
            }

            return hash;
        }
    }

    public override string ToString()
    {
        string text =
            $"sprint x{SprintSpeed:0.##} stamina x{SprintStamina:0.##} acceleration x{Acceleration:0.##} turn " +
            $"x{Turn:0.##} jump x{Jump:0.##} sprintOn={SprintOn}";
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RideFactors.ToString", LogPace.Often, $"RideFactors.ToString: {text}");
        }

        return text;
    }
}
