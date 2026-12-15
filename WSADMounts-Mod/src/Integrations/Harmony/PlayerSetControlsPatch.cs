// PlayerSetControlsPatch.cs - rider side: replaces the game's player controls while the local player rides a saddle

using HarmonyLib;
using KydlCore.Common;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Domain;
using WSADMounts.Features.Riding.Infrastructure;

namespace WSADMounts.Integrations.Harmony;

/// <summary>
///     Rider side (D-037): while the local player rides a saddle, the game's Player.SetControls dismounts on jump,
///     attack, secondary attack and dodge. This prefix asks <see cref="MountActionRules" />; the presses of switched-on
///     parts are taken from the game (no dismount, the rider does not swing) and become the mount's jump / attack
///     (<see cref="MountActions" />). The mod's own Tertiary Attack Key (own-keys style) is no game button:
///     <see cref="TertiaryKey" /> remembers its press. Use (E) still dismounts (Player.Update, not here). Runs every
///     frame: returns at once without one of the five presses (PROJECT_RULES 38). Valheim 1.0.30.
/// </summary>
[HarmonyPatch(typeof(Player), nameof(Player.SetControls))]
internal static class PlayerSetControlsPatch
{
    private static readonly AccessTools.FieldRef<Sadle, Character> MountOf =
        AccessTools.FieldRefAccess<Sadle, Character>("m_character");

    private static readonly AccessTools.FieldRef<Sadle, ZNetView> ViewOf =
        AccessTools.FieldRefAccess<Sadle, ZNetView>("m_nview");

    internal static void Prefix(Player __instance, ref bool attack, ref bool attackHold, ref bool secondaryAttack,
        ref bool secondaryAttackHold, ref bool jump, ref bool dodge)
    {
        bool mine = RidingFeature.Running != null && __instance == Player.m_localPlayer;
        bool pressed = jump || attack || secondaryAttack;
        bool more = dodge || TertiaryKey.Pending;
        if (mine && (pressed || more) && __instance.GetDoodadController() is Sadle saddle)
        {
            bool tertiary = TertiaryKey.Take();
            if (ModLog.IsDue("PlayerSetControlsPatch.press", LogPace.Seldom))
            {
                ModLog.Verbose(
                    $"PlayerSetControlsPatch: press while riding {saddle.name} (jump {jump}, attack {attack}, " +
                    $"secondary {secondaryAttack}, dodge {dodge}, tertiary {tertiary})");
            }

            Character mount = MountOf(saddle);
            MountActionDecision decision = Decide(mount, jump, attack, secondaryAttack, dodge, tertiary);
            Apply(decision, ref attack, ref attackHold, ref secondaryAttack, ref secondaryAttackHold, ref jump,
                ref dodge);
            bool requested = MountActions.Request(mount, ViewOf(saddle), decision.Action);
            ModLog.Verbose(
                $"PlayerSetControlsPatch: {decision} -> requested {requested}, presses left for the game: jump " +
                $"{jump}, attack {attack}, secondary {secondaryAttack}, dodge {dodge}");
        }
    }

    private static MountActionDecision Decide(Character mount, bool jump, bool attack, bool secondaryAttack,
        bool dodge, bool tertiary)
    {
        var switches = new MountSwitches(RidingFeature.JumpOnFor(mount), RidingFeature.AttackOnFor(mount),
            RidingFeature.SteeringOnFor(mount), RidingFeature.AttackStyle);
        return MountActionRules.Decide(new MountActionInput(jump, attack, secondaryAttack, dodge, switches, tertiary));
    }

    private static void Apply(MountActionDecision decision, ref bool attack, ref bool attackHold,
        ref bool secondaryAttack, ref bool secondaryAttackHold, ref bool jump, ref bool dodge)
    {
        if (decision.TakeJump)
        {
            jump = false;
        }

        if (decision.TakeAttack)
        {
            attack = false;
            attackHold = false;
        }

        if (decision.TakeSecondary)
        {
            secondaryAttack = false;
            secondaryAttackHold = false;
        }

        if (decision.TakeDodge)
        {
            dodge = false;
        }
    }
}
