// SadleUpdateRidingPatch.cs - owner side: walks the ridden mount with the steering decision

using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using KydlCore.Common;
using WSADMounts.Configuration;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Domain;
using WSADMounts.Features.Riding.Infrastructure;

namespace WSADMounts.Integrations.Harmony;

/// <summary>
///     Owner side: the game's Sadle.UpdateRiding walks the mount with MonsterAI.MoveTowards, which also turns it toward
///     the walk direction. While the rider steps back, this postfix turns the facing back to the camera direction and
///     moves the mount backwards at <see cref="ModSettings.BackStepSpeedFactor" /> of its walk speed
///     (Character.UpdateWalking: velocity = moveDir * speed, so the length of moveDir scales the speed). Valheim
///     1.0.21.
/// </summary>
[HarmonyPatch(typeof(Sadle), nameof(Sadle.UpdateRiding))]
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the Prefix / Postfix of a patch class by reflection")]
internal static class SadleUpdateRidingPatch
{
    private static void Postfix(Sadle __instance, ref bool __result, Character ___m_character, MonsterAI ___m_monsterAI)
    {
        // ride feel (D-037): ridden values while a rider is on, the mount's own values back afterwards or with the mod
        // off
        bool ridden = RidingFeature.Running != null && ___m_character != null && __instance.HaveValidUser();
        MountTuning.Update(__instance, ___m_character, ridden);
        if (ridden && MountOverrides.Allows(___m_character, MountFunction.Controls) &&
            MountStop.Hold(__instance, ___m_character, ___m_monsterAI))
        {
            // instant stop (D-041): MonsterAI must not run its own branches (idle wander) under a rider who stopped
            __result = true;
        }

        ModLog.Every("SadleUpdateRidingPatch.Postfix", LogPace.Often,
            $"SadleUpdateRidingPatch.Postfix: ridden {ridden}, riding {__result}, mount {___m_character}");
        ApplyBackStep(__instance, ___m_character, __result);
    }

    /// <summary>The back step of a mount whose rider holds back (the game walks every other mount).</summary>
    private static void ApplyBackStep(Sadle saddle, Character mount, bool riding)
    {
        bool backing = riding && MountSteering.AnyBacking && mount != null;
        MountSteerState state = backing && MountSteering.IsBacking(mount) ? MountSteering.Find(saddle) : null;
        if (state != null)
        {
            StepBack(mount, state);
        }

        if (state == null && ModLog.IsDue("SadleUpdateRidingPatch.vanilla", LogPace.Rare))
        {
            ModLog.Verbose(
                $"SadleUpdateRidingPatch: no back step (riding {riding}, any mount " +
                $"backing {MountSteering.AnyBacking}) - the game walks the mount");
        }
    }

    private static void StepBack(Character mount, MountSteerState state)
    {
        float factor = ModSettings.BackStepSpeedFactor.Value;
        mount.SetLookDir(state.Face);
        mount.SetMoveDir(state.Move * factor);
        mount.SetRun(false);
        ModLog.Every("SadleUpdateRidingPatch.back", LogPace.Often,
            $"SadleUpdateRidingPatch: {mount.m_name} steps back - face=({state.Face.x:0.##},{state.Face.z:0.##}) " +
            $"move=({state.Move.x:0.##},{state.Move.z:0.##}) x{factor:0.##} of walk, " +
            $"velocity {mount.GetVelocity().magnitude:0.##} m/s");
    }
}
