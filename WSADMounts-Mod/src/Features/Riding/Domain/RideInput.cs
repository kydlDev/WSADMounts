// RideInput.cs - what the rider's client knows in one control tick, copied out of the game

using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     What the rider's client knows in one control tick, copied out of the game (no game types, so the rule is
///     unit-tested). Move is the game's own move input (keys or the left stick: x = right, z = forward, each -1..1);
///     Look is the camera's look direction.
/// </summary>
internal readonly record struct RideInput
{
    internal RideInput(RideVector move, RideVector look, bool run, bool autoRunPressed, bool block, bool cruising)
    {
        MoveX = move.X;
        MoveZ = move.Z;
        LookX = look.X;
        LookZ = look.Z;
        Run = run;
        AutoRunPressed = autoRunPressed;
        Block = block;
        Cruising = cruising;

        if (RuleLog.Take("RideInput.ctor", LogPace.Often))
        {
            RuleLog.Verbose(
                $"RideInput: move=({move.X},{move.Z}), look=({look.X},{look.Z}), run={run}, " +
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
