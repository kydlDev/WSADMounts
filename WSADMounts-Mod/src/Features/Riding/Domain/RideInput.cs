// RideInput.cs - what the rider's client knows in one control tick, copied out of the game

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     What the rider's client knows in one control tick, copied out of the game (no game types, so the rule is
///     unit-tested). Move is the game's own move input (keys or the left stick: x = right, z = forward, each -1..1);
///     Look is the camera's look direction.
/// </summary>
internal readonly struct RideInput : IEquatable<RideInput>
{
    [SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
        Justification = "One immutable value of eight control readings, filled in one place from the game input")]
    internal RideInput(float moveX, float moveZ, float lookX, float lookZ, bool run, bool autoRunPressed, bool block,
        bool cruising)
    {
        MoveX = moveX;
        MoveZ = moveZ;
        LookX = lookX;
        LookZ = lookZ;
        Run = run;
        AutoRunPressed = autoRunPressed;
        Block = block;
        Cruising = cruising;

        if (RuleLog.Due("RideInput.ctor", LogPace.Often))
        {
            RuleLog.Verbose(
                $"RideInput: moveX={moveX}, moveZ={moveZ}, lookX={lookX}, lookZ={lookZ}, run={run}, " +
                $"autoRunPressed={autoRunPressed}, block={block}, cruising={cruising} (one sample every 2 s)");
        }
    }

    /// <summary>Sideways input, -1 (left) .. 1 (right).</summary>
    internal float MoveX { get; }

    /// <summary>Forward input, -1 (back) .. 1 (forward).</summary>
    internal float MoveZ { get; }

    /// <summary>Camera look direction, world x (any length, the rule flattens and normalises it).</summary>
    internal float LookX { get; }

    /// <summary>Camera look direction, world z.</summary>
    internal float LookZ { get; }

    /// <summary>The run key is held.</summary>
    internal bool Run { get; }

    /// <summary>The auto-run key was pressed in this tick (an edge, the game passes it once per press).</summary>
    internal bool AutoRunPressed { get; }

    /// <summary>The block key is held (vanilla: turn in place).</summary>
    internal bool Block { get; }

    /// <summary>Whether the rider was cruising (auto-run) before this tick.</summary>
    internal bool Cruising { get; }

    /// <summary>Same values in every field (value equality).</summary>
    public bool Equals(RideInput other)
    {
        bool same = EqualityComparer<float>.Default.Equals(MoveX, other.MoveX) &&
                    EqualityComparer<float>.Default.Equals(MoveZ, other.MoveZ) &&
                    EqualityComparer<float>.Default.Equals(LookX, other.LookX) &&
                    EqualityComparer<float>.Default.Equals(LookZ, other.LookZ) &&
                    EqualityComparer<bool>.Default.Equals(Run, other.Run) &&
                    EqualityComparer<bool>.Default.Equals(AutoRunPressed, other.AutoRunPressed) &&
                    EqualityComparer<bool>.Default.Equals(Block, other.Block) &&
                    EqualityComparer<bool>.Default.Equals(Cruising, other.Cruising);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RideInput.Equals", LogPace.Often, $"RideInput.Equals: {same} (this={this}, other={other})");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is RideInput other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RideInput.Equals(object)", LogPace.Often, $"RideInput.Equals(object): {same} (obj={obj})");
        }

        return same;
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(MoveX);
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(MoveZ);
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(LookX);
            hash = hash * 31 + EqualityComparer<float>.Default.GetHashCode(LookZ);
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(Run);
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(AutoRunPressed);
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(Block);
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(Cruising);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("RideInput.GetHashCode", LogPace.Often, $"RideInput.GetHashCode: {hash} (this={this})");
            }

            return hash;
        }
    }

    public override string ToString()
    {
        string text =
            $"move=({MoveX:0.##},{MoveZ:0.##}) look=({LookX:0.##},{LookZ:0.##}) run={Run} " +
            $"autoRunPressed={AutoRunPressed} block={Block} cruising={Cruising}";
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RideInput.ToString", LogPace.Often, $"RideInput.ToString: {text}");
        }

        return text;
    }
}
