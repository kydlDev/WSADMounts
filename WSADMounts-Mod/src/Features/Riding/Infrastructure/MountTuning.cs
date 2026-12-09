// MountTuning.cs - the ride feel

using System.Collections.Generic;
using KydlCore.Common;
using WSADMounts.Configuration;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Domain;

namespace WSADMounts.Features.Riding.Infrastructure;

/// <summary>
///     The ride feel (D-037): while a mount has a rider, its owner gives it the values of
///     <see cref="RideTuningRules" /> (faster acceleration and turning, faster sprint with less stamina drain); when
///     nobody rides it any more, or the mod is off, the mount gets its own values back. Called from the
///     Sadle.UpdateRiding postfix, which runs only on the mount's owner (MonsterAI.UpdateAI). Factors are read every
///     tick, so a change in KydlTools applies at once (PROJECT_RULES 17); nothing is written while they stay the same.
/// </summary>
internal static class MountTuning
{
    /// <summary>At most this many mounts are remembered at once.</summary>
    private const int MaxTracked = 16;

    private static readonly Dictionary<Character, Applied> Tuned = new();

    /// <summary>Whether this mount carries the ridden values now (lab hooks).</summary>
    internal static bool IsTuned(Character mount)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("MountTuning.IsTuned", LogPace.Often, $"MountTuning.IsTuned(mount={mount})");
        }

        return mount != null && Tuned.ContainsKey(mount);
    }

    /// <summary>
    ///     One AI tick of a saddled mount on its owner. Expected outcome: the mount carries the ridden values exactly
    ///     while it is ridden.
    /// </summary>
    internal static bool Update(Sadle saddle, Character mount, bool ridden)
    {
        bool result;
        if (mount == null)
        {
            // Sadle.UpdateRiding can run a frame before its m_character is set (bug found by the user: a freshly tamed,
            // unridden mount spammed a NullReferenceException here every frame, which stalled the whole game's input,
            // not just the mount's)
            if (ModLog.IsDue("MountTuning.noMount", LogPace.Rare))
            {
                ModLog.Verbose(
                    $"MountTuning: saddle {(saddle != null ? saddle.name : "<none>")} has no character yet " +
                    $"(ridden {ridden}) - nothing to tune this frame");
            }

            result = true;
        }
        else if (!ridden)
        {
            // rule 38: an unridden mount that was never tuned costs one dictionary lookup (and a cheap throttle check)
            if (ModLog.IsDue("MountTuning.unridden", LogPace.Rare))
            {
                ModLog.Verbose($"MountTuning: {mount.m_name} not ridden, {Tuned.Count} mount(s) carry ridden values");
            }

            result = Tuned.Count == 0 || !Tuned.ContainsKey(mount) || Restore(saddle, mount, "nobody rides it");
        }
        else
        {
            result = UpdateRidden(saddle, mount);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("MountTuning.Update", LogPace.Often,
                $"MountTuning.Update: returns {result} - inputs (saddle={saddle}, mount={mount}, ridden={ridden})");
        }

        return result;
    }

    /// <summary>The ridden mount: nothing to do while its values are the wanted ones, else tune it again.</summary>
    private static bool UpdateRidden(Sadle saddle, Character mount)
    {
        RideFactors factors = Current(mount);
        bool unchanged = Tuned.TryGetValue(mount, out Applied applied) && applied.Factors.SameAs(factors);
        if (unchanged)
        {
            if (ModLog.IsDue("MountTuning.same", LogPace.Rare))
            {
                ModLog.Verbose($"MountTuning: {mount.m_name} ridden, values unchanged ({factors})");
            }
        }
        else
        {
            Retune(saddle, mount, applied, factors);
        }

        bool result = unchanged || Tuned.ContainsKey(mount);
        if (RuleLog.IsOn())
        {
            ModLog.Every("MountTuning.UpdateRidden", LogPace.Often,
                $"MountTuning.UpdateRidden: returns {result} (unchanged {unchanged}, {mount.m_name})");
        }

        return result;
    }

    /// <summary>Remembers the mount's own values (the first time) and gives it the ridden ones.</summary>
    private static void Retune(Sadle saddle, Character mount, Applied applied, RideFactors factors)
    {
        Applied entry = applied;
        if (entry == null)
        {
            Prune();
            entry = new Applied { Own = Read(saddle, mount) };
            Tuned[mount] = entry;
        }

        entry.Factors = factors;
        RideTuning tuned = RideTuningRules.Tune(entry.Own, factors);
        Write(saddle, mount, tuned);
        ModLog.State($"ride feel of {mount.m_name}", "own values", "ridden values",
            $"{factors}: {entry.Own} -> {tuned}");
    }

    /// <summary>Gives the mount its own values back. Expected outcome: the mount is no longer tuned.</summary>
    internal static bool Restore(Sadle saddle, Character mount, string why)
    {
        if (mount != null && Tuned.TryGetValue(mount, out Applied applied))
        {
            Write(saddle, mount, applied.Own);
            Tuned.Remove(mount);
            ModLog.State($"ride feel of {mount.m_name}", "ridden values", "own values", $"{why}: {applied.Own}");
        }

        ModLog.Verbose(
            $"MountTuning.Restore: {(mount != null ? mount.m_name : "<none>")} ({why}) -> tuned {IsTuned(mount)}");
        return !IsTuned(mount);
    }

    // a part of the mod that is off for this mount leaves the mount's own value (factor 1) in place
    private static RideFactors Current(Character mount)
    {
        bool controls = MountOverrides.Allows(mount, MountFunction.Controls);
        bool jump = MountOverrides.Allows(mount, MountFunction.Jump);
        var current =
            new RideFactors(
                ModSettings.SprintSpeedFactor.Value, ModSettings.SprintStaminaFactor.Value,
                controls ? ModSettings.RideAccelerationFactor.Value : 1f,
                controls ? ModSettings.RideTurnFactor.Value : 1f,
                jump ? ModSettings.RideJumpFactor.Value : 1f, RidingFeature.SprintOnFor(mount));
        if (RuleLog.IsOn())
        {
            ModLog.Every("MountTuning.Current", LogPace.Often, $"MountTuning.Current: {current}");
        }

        return current;
    }

    private static RideTuning Read(Sadle saddle, Character mount)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("MountTuning.Read", LogPace.Often, $"MountTuning.Read(saddle={saddle}, mount={mount})");
        }

        return new RideTuning(mount.m_acceleration, mount.m_turnSpeed, mount.m_runTurnSpeed, mount.m_runSpeed,
            saddle != null ? saddle.m_runStaminaDrain : 0f, mount.m_jumpForce);
    }

    private static void Write(Sadle saddle, Character mount, RideTuning values)
    {
        mount.m_acceleration = values.Acceleration;
        mount.m_turnSpeed = values.TurnSpeed;
        mount.m_runTurnSpeed = values.RunTurnSpeed;
        mount.m_runSpeed = values.RunSpeed;
        mount.m_jumpForce = values.JumpForce;
        if (saddle != null)
        {
            saddle.m_runStaminaDrain = values.RunStaminaDrain;
        }

        ModLog.Verbose($"MountTuning.Write: {mount.m_name} now {Read(saddle, mount)}");
    }

    private static void Prune()
    {
        if (Tuned.Count < MaxTracked)
        {
            ModLog.Verbose($"MountTuning.Prune: {Tuned.Count} mount(s) tuned, nothing to forget yet");
            return;
        }

        var gone = new List<Character>();
        foreach (Character known in Tuned.Keys)
        {
            if (known == null)
            {
                gone.Add(known);
            }
        }

        gone.ForEach(g => Tuned.Remove(g));
        ModLog.Verbose($"MountTuning.Prune: {gone.Count} unloaded mount(s) forgotten, {Tuned.Count} left");
    }

    private sealed class Applied
    {
        internal RideFactors Factors;
        internal RideTuning Own;
    }
}
