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

        {
            bool returnedAt24 = mount != null && Tuned.ContainsKey(mount);
            if (RuleLog.IsOn())
            {
                ModLog.Every("MountTuning.IsTuned:24", LogPace.Often,
                    $"MountTuning.IsTuned: returns {returnedAt24} (line 24)");
            }

            return returnedAt24;
        }
    }

    /// <summary>
    ///     One AI tick of a saddled mount on its owner. Expected outcome: the mount carries the ridden values exactly
    ///     while it is ridden.
    /// </summary>
    internal static bool Update(Sadle saddle, Character mount, bool ridden)
    {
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

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("MountTuning.Update:45", LogPace.Often,
                        $"MountTuning.Update: returns true (line 45) - inputs (saddle={saddle}, mount={mount}, " +
                        $"ridden={ridden})");
                }

                return true;
            }
        }

        if (!ridden)
        {
            // rule 38: an unridden mount that was never tuned costs one dictionary lookup (and a cheap throttle check)
            if (ModLog.IsDue("MountTuning.unridden", LogPace.Rare))
            {
                ModLog.Verbose($"MountTuning: {mount.m_name} not ridden, {Tuned.Count} mount(s) carry ridden values");
            }

            {
                bool returnedAt56 = Tuned.Count == 0 || !Tuned.ContainsKey(mount) ||
                                    Restore(saddle, mount, "nobody rides it");
                if (RuleLog.IsOn())
                {
                    ModLog.Every("MountTuning.Update:56", LogPace.Often,
                        $"MountTuning.Update: returns {returnedAt56} (line 56)");
                }

                return returnedAt56;
            }
        }

        RideFactors factors = Current();
        if (Tuned.TryGetValue(mount, out Applied applied) && applied.Factors.SameAs(factors))
        {
            if (ModLog.IsDue("MountTuning.same", LogPace.Rare))
            {
                ModLog.Verbose($"MountTuning: {mount.m_name} ridden, values unchanged ({factors})");
            }

            {
                bool returnedAt67 = applied.Factors.SameAs(factors);
                if (RuleLog.IsOn())
                {
                    ModLog.Every("MountTuning.Update:67", LogPace.Often,
                        $"MountTuning.Update: returns {returnedAt67} (line 67)");
                }

                return returnedAt67;
            }
        }

        if (applied == null)
        {
            Prune();
            applied = new Applied { Own = Read(saddle, mount) };
            Tuned[mount] = applied;
        }

        applied.Factors = factors;
        RideTuning tuned = RideTuningRules.Tune(applied.Own, factors);
        Write(saddle, mount, tuned);
        ModLog.State($"ride feel of {mount.m_name}", "own values", "ridden values",
            $"{factors}: {applied.Own} -> {tuned}");
        {
            bool returnedAt82 = Tuned.ContainsKey(mount);
            if (RuleLog.IsOn())
            {
                ModLog.Every("MountTuning.Update:82", LogPace.Often,
                    $"MountTuning.Update: returns {returnedAt82} (line 82)");
            }

            return returnedAt82;
        }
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
        {
            bool returnedAt97 = !IsTuned(mount);
            if (RuleLog.IsOn())
            {
                ModLog.Every("MountTuning.Restore:97", LogPace.Often,
                    $"MountTuning.Restore: returns {returnedAt97} (line 97)");
            }

            return returnedAt97;
        }
    }

    private static RideFactors Current()
    {
        var current =
            new RideFactors(
                ModSettings.SprintSpeedFactor.Value, ModSettings.SprintStaminaFactor.Value,
                ModSettings.RideAccelerationFactor.Value,
                ModSettings.RideTurnFactor.Value, ModSettings.RideJumpFactor.Value, RidingFeature.SprintOn);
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
