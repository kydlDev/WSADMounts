// RideTuning.cs - the movement values of a mount that the ride feel changes

using System;
using System.Collections.Generic;
using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     The movement values of a mount that the ride feel changes (D-037): the game's Character m_acceleration,
///     m_turnSpeed, m_runTurnSpeed, m_runSpeed, m_jumpForce and the saddle's m_runStaminaDrain. Used for the prefab's
///     own values and for the values applied while it is ridden.
/// </summary>
internal readonly struct RideTuning : IEquatable<RideTuning>
{
    internal RideTuning(float acceleration, float turnSpeed, float runTurnSpeed, float runSpeed, float runStaminaDrain,
        float jumpForce)
    {
        Acceleration = acceleration;
        TurnSpeed = turnSpeed;
        RunTurnSpeed = runTurnSpeed;
        RunSpeed = runSpeed;
        RunStaminaDrain = runStaminaDrain;
        JumpForce = jumpForce;

        if (RuleLog.Due("RideTuning.ctor", LogPace.Often))
        {
            RuleLog.Verbose(
                $"RideTuning: acceleration={acceleration}, turnSpeed={turnSpeed}, runTurnSpeed={runTurnSpeed}, " +
                $"runSpeed={runSpeed}, runStaminaDrain={runStaminaDrain}, jumpForce={jumpForce} (one sample " +
                $"every 2 s)");
        }
    }

    /// <summary>
    ///     How fast the mount reaches its speed (the game's m_acceleration, 0.5 on Lox / Asksvin / Moose).
    /// </summary>
    internal float Acceleration { get; }

    /// <summary>Turn rate while walking, degrees per second.</summary>
    internal float TurnSpeed { get; }

    /// <summary>Turn rate while running, degrees per second.</summary>
    internal float RunTurnSpeed { get; }

    /// <summary>Run speed, metres per second.</summary>
    internal float RunSpeed { get; }

    /// <summary>Saddle stamina used per second of running.</summary>
    internal float RunStaminaDrain { get; }

    /// <summary>
    ///     Upward jump speed, m/s (the game's m_jumpForce, 10 on Lox / Asksvin / Moose: the Lox rises 2.4 m).
    /// </summary>
    internal float JumpForce { get; }

    /// <summary>Same values in every field (value equality).</summary>
    public bool Equals(RideTuning other)
    {
        bool same = EqualityComparer<float>.Default.Equals(Acceleration, other.Acceleration) &&
                    EqualityComparer<float>.Default.Equals(TurnSpeed, other.TurnSpeed) &&
                    EqualityComparer<float>.Default.Equals(RunTurnSpeed, other.RunTurnSpeed) &&
                    EqualityComparer<float>.Default.Equals(RunSpeed, other.RunSpeed) &&
                    EqualityComparer<float>.Default.Equals(RunStaminaDrain, other.RunStaminaDrain) &&
                    EqualityComparer<float>.Default.Equals(JumpForce, other.JumpForce);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RideTuning.Equals", LogPace.Often,
                $"RideTuning.Equals: {same} (this={this}, other={other})");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is RideTuning other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RideTuning.Equals(object)", LogPace.Often, $"RideTuning.Equals(object): {same} (obj={obj})");
        }

        return same;
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(Acceleration);
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(TurnSpeed);
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(RunTurnSpeed);
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(RunSpeed);
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(RunStaminaDrain);
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(JumpForce);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("RideTuning.GetHashCode", LogPace.Often, $"RideTuning.GetHashCode: {hash} (this={this})");
            }

            return hash;
        }
    }

    public override string ToString()
    {
        string text =
            $"acceleration={Acceleration:0.##} turn={TurnSpeed:0.#} deg/s runTurn={RunTurnSpeed:0.#} deg/s " +
            $"run={RunSpeed:0.##} m/s drain={RunStaminaDrain:0.##}/s jump={JumpForce:0.##} m/s";
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RideTuning.ToString", LogPace.Often, $"RideTuning.ToString: {text}");
        }

        return text;
    }
}
