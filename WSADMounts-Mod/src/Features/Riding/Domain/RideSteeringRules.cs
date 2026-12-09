// RideSteeringRules.cs - the steering rule of a ridden mount with the custom controls on

using System;
using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     The steering rule of a ridden mount with the custom controls on (D-004, D-005, D-018): direction keys / the
///     stick move the mount camera-relative like walking on foot, backwards input steps it backwards while it keeps
///     facing the camera direction, releasing every key stops it, auto-run cruises ahead until a direction key is used,
///     run alone runs ahead and block alone turns in place (vanilla). Pure: facts in, decision out (unit-tested in
///     tests/Unit/RideSteeringRulesTests.cs). Runs every control tick: its debug lines are throttled (PROJECT_RULES
///     38), except the line that says the decided branch changed.
/// </summary>
internal static class RideSteeringRules
{
    /// <summary>A camera direction shorter than this has no direction.</summary>
    private const float MinLookLength = 0.0001f;

    /// <summary>
    ///     Stick input below this length counts as no input (a resting controller stick drifts a little).
    /// </summary>
    internal const float DeadZone = 0.1f;

    /// <summary>
    ///     Forward input below minus this value is a backward step (keys give -1; a stick pulled back a third of the
    ///     way).
    /// </summary>
    internal const float BackThreshold = 0.3f;

    /// <summary>Seconds between two debug lines of the same kind while the branch stays the same.</summary>
    internal const double LogEverySeconds = 2d;

    internal const string NoLook = "no look direction",
        Stopped = "no input, stop",
        Cruise = "cruising ahead",
        RunAhead = "run key alone, run ahead",
        TurnInPlace = "block alone, turn in place",
        StepBack = "backward input, step back",
        MoveCameraRelative = "direction input, move camera-relative",
        CruiseStop = "backward input while cruising: stop and end the auto-run";

    // Stryker disable once String : only decides whether the debug line says "branch changed"
    private static string _lastReason = string.Empty;

    /// <summary>
    ///     Expected outcome: one <see cref="RideCommand" /> per branch (the Reason names it). A zero look direction
    ///     gives NoChange, so a broken camera reading never turns the mount.
    /// </summary>
    internal static RideCommand Decide(RideInput input)
    {
        RideCommand result;
        float lookLength = (float)Math.Sqrt(input.LookX * input.LookX + input.LookZ * input.LookZ);
        // Stryker disable once Equality : the exact float boundary 0.0001 cannot come from a real camera direction
        if (lookLength < MinLookLength || float.IsNaN(lookLength))
        {
            result = new RideCommand(0f, 0f, 0f, 0f, RideSpeed.NoChange, false, input.Cruising, NoLook);
        }
        else
        {
            float fx = input.LookX / lookLength;
            float fz = input.LookZ / lookLength;
            float moveLength = (float)Math.Sqrt(input.MoveX * input.MoveX + input.MoveZ * input.MoveZ);
            // Stryker disable once Equality : a stick exactly on the dead-zone edge (0.1) is not a distinct case worth
            // a test
            bool hasMove = moveLength >= DeadZone;
            bool cruising = Cruising(input, hasMove);
            if (input.Cruising && hasMove && input.MoveZ < -BackThreshold)
            {
                // user 2026-11-25 (D-041): with auto-run on, S stops the mount (no back step on that press)
                result = new RideCommand(0f, 0f, 0f, 0f, RideSpeed.Stop, false, false, CruiseStop);
            }
            else
            {
                result = hasMove ? WithMove(input, fx, fz, cruising) : NoMove(input, fx, fz, cruising);
            }
        }

        // Stryker disable all : the lines down to the return only decide what the debug log says
        bool changed = !string.Equals(result.Reason, _lastReason, StringComparison.Ordinal);
        _lastReason = result.Reason;
        if (changed || RuleLog.Due("RideSteeringRules.Decide", LogEverySeconds))
        {
            RuleLog.Verbose(
                $"RideSteeringRules.Decide: {(changed ? $"branch {_lastReason} -> {result.Reason}" : "same branch")} " +
                $"- input {RuleLog.Shown(input)} -> {RuleLog.Shown(result)}");
        }

        {
            RideCommand returnedAt85 = result;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"RideSteeringRules.Decide: returns {returnedAt85} (line 85)");
            }

            return returnedAt85;
        }
        // Stryker restore all
    }

    /// <summary>
    ///     Auto-run: a press toggles it; it keeps going while the rider steers with the other direction keys and when
    ///     they are released; only backward input (S) ends it (user 2026-11-25, D-041). Expected outcome: the cruise
    ///     state after this tick.
    /// </summary>
    private static bool Cruising(RideInput input, bool hasMove)
    {
        bool backward = hasMove && input.MoveZ < -BackThreshold;
        bool next = !backward && (input.AutoRunPressed ? !input.Cruising : input.Cruising);
        // Stryker disable once Equality : only decides whether the cruise change is logged
        if (next != input.Cruising)
        {
            RuleLog.Verbose(
                $"RideSteeringRules.Cruising: {input.Cruising} -> {next} (hasMove={hasMove}, " +
                $"autoRunPressed={input.AutoRunPressed})");
        }

        {
            bool returnedAt106 = next;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"RideSteeringRules.Cruising: returns {returnedAt106} (line 106)");
            }

            return returnedAt106;
        }
    }

    /// <summary>
    ///     A direction is held: camera-relative like the player on foot (move.z * look + move.x * right, right =
    ///     (look.z, -look.x)).
    /// </summary>
    private static RideCommand WithMove(RideInput input, float fx, float fz, bool cruising)
    {
        float wx = input.MoveZ * fx + input.MoveX * fz;
        float wz = input.MoveZ * fz - input.MoveX * fx;
        float worldLength = (float)Math.Sqrt(wx * wx + wz * wz);
        wx /= worldLength;
        wz /= worldLength;
        bool back = input.MoveZ < -BackThreshold;
        RideSpeed speed = !back && input.Run ? RideSpeed.Run : RideSpeed.Walk;
        RideCommand result = back
            ? new RideCommand(fx, fz, wx, wz, speed, true, false, StepBack)
            : new RideCommand(wx, wz, wx, wz, speed, false, cruising, MoveCameraRelative);
        if (RuleLog.Due("RideSteeringRules.WithMove", LogEverySeconds))
        {
            RuleLog.Verbose(
                $"RideSteeringRules.WithMove: world move ({wx:0.###},{wz:0.###}) from length {worldLength:0.###}, " +
                $"back={back} (moveZ {input.MoveZ:0.##} vs -{BackThreshold})");
        }

        {
            RideCommand returnedAt132 = result;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"RideSteeringRules.WithMove: returns {returnedAt132} (line 132)");
            }

            return returnedAt132;
        }
    }

    /// <summary>
    ///     S that stopped an auto-run does not step back while it is still held (user 2026-11-25, D-041): the latch
    ///     holds until the backward input is released. Expected outcome: the latch for the next tick.
    /// </summary>
    internal static bool BackLatch(bool latched, bool stoppedCruise, float moveZ)
    {
        bool next = (latched || stoppedCruise) && moveZ < -BackThreshold;
        // Stryker disable once Equality : only decides whether the latch change is logged
        if (next != latched)
        {
            RuleLog.Verbose(
                $"RideSteeringRules.BackLatch: {latched} -> {next} (stopped cruise {stoppedCruise}, " +
                $"moveZ {moveZ:0.##})");
        }

        {
            bool returnedAt150 = next;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"RideSteeringRules.BackLatch: returns {returnedAt150} (line 150)");
            }

            return returnedAt150;
        }
    }

    /// <summary>No direction is held: cruise, run ahead, turn in place or stop, in that order.</summary>
    private static RideCommand NoMove(RideInput input, float fx, float fz, bool cruising)
    {
        RideCommand result;
        if (cruising)
        {
            result = new RideCommand(fx, fz, fx, fz, input.Run ? RideSpeed.Run : RideSpeed.Walk, false, true, Cruise);
        }
        else if (input.Run)
        {
            result = new RideCommand(fx, fz, fx, fz, RideSpeed.Run, false, false, RunAhead);
        }
        else if (input.Block)
        {
            result = new RideCommand(fx, fz, 0f, 0f, RideSpeed.Turn, false, false, TurnInPlace);
        }
        else
        {
            result = new RideCommand(0f, 0f, 0f, 0f, RideSpeed.Stop, false, false, Stopped);
        }

        if (RuleLog.Due("RideSteeringRules.NoMove", LogEverySeconds))
        {
            RuleLog.Verbose(
                $"RideSteeringRules.NoMove: cruising={cruising} run={input.Run} block={input.Block} " +
                $"-> {result.Reason}");
        }

        {
            RideCommand returnedAt181 = result;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"RideSteeringRules.NoMove: returns {returnedAt181} (line 181)");
            }

            return returnedAt181;
        }
    }
}
