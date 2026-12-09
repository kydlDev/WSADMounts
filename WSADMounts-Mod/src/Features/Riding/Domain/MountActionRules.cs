// MountActionRules.cs - which mount action a rider's press starts, and which presses no longer dismount

using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     Which mount action a rider's press starts, and which presses no longer dismount (D-037, user 2026-11-25): Space
///     = the mount jumps, primary attack = its light attack, secondary attack = its other attacks in turn, dodge does
///     nothing; dismount stays on Use (E), which the mod never touches. A part that is switched off leaves its press to
///     the game, which dismounts on it as in the base game. Pure: facts in, decision out (unit-tested in
///     tests/Unit/MountActionRulesTests.cs).
/// </summary>
internal static class MountActionRules
{
    internal const string NoPress = "no press",
        Attack = "attack: light attack",
        Secondary = "secondary attack: next heavy attack",
        Jump = "jump: the mount jumps",
        DodgeOnly = "dodge: no dismount, nothing else",
        Game = "switched off: the game's dismount",
        SecondaryOwn = "secondary attack: the second attack (own keys)",
        Tertiary = "tertiary attack key: the third attack (own keys)";

    /// <summary>The index of the second attack among the mount's attacks (own-keys style).</summary>
    internal const int SecondIndex = 1;

    /// <summary>The index of the third attack among the mount's attacks (own-keys style).</summary>
    internal const int ThirdIndex = 2;

    /// <summary>The index of the light attack among the mount's attacks (its first attack item).</summary>
    internal const int LightIndex = 0;

    /// <summary>
    ///     Expected outcome: the action of the first press that a switched-on part uses, in the order attack, secondary
    ///     attack, jump (one action per frame; the others are still taken so they do not dismount), and every press of
    ///     a switched-on part taken.
    /// </summary>
    internal static MountActionDecision Decide(MountActionInput input)
    {
        MountSwitches on = input.Switches;
        bool takeAttack = input.Attack && on.AttackOn;
        bool takeSecondary = input.Secondary && on.AttackOn;
        bool takeJump = input.Jump && on.JumpOn;
        bool takeDodge = input.Dodge && on.ControlsOn;
        bool ownKeys = on.AttackStyle == MountAttackStyle.OwnKeys;
        bool takeTertiary = input.Tertiary && on.AttackOn && ownKeys;

        MountActionKind action = PickAttack(takeAttack, takeSecondary, takeTertiary, ownKeys, out string reason);
        if (action == MountActionKind.None)
        {
            action = PickOther(input, takeJump, takeDodge, out reason);
        }

        var result =
            new MountActionDecision(action, takeJump, takeAttack, takeSecondary, takeDodge, reason, takeTertiary);
        // Stryker disable once all : only decides whether the debug line is written
        if (input.AnyPress && RuleLog.IsOn())
        {
            RuleLog.Verbose($"MountActionRules.Decide: {RuleLog.Shown(input)} -> {RuleLog.Shown(result)}");
        }

        return result;
    }

    /// <summary>
    ///     The attack the presses ask for, in the order attack, own-keys secondary, heavy, tertiary; None for none.
    /// </summary>
    private static MountActionKind PickAttack(bool takeAttack, bool takeSecondary, bool takeTertiary, bool ownKeys,
        out string reason)
    {
        MountActionKind action;
        if (takeAttack)
        {
            action = MountActionKind.LightAttack;
            reason = Attack;
        }
        else if (takeSecondary && ownKeys)
        {
            action = MountActionKind.SecondaryAttack;
            reason = SecondaryOwn;
        }
        else if (takeSecondary)
        {
            action = MountActionKind.HeavyAttack;
            reason = Secondary;
        }
        else if (takeTertiary)
        {
            action = MountActionKind.TertiaryAttack;
            reason = Tertiary;
        }
        else
        {
            action = MountActionKind.None;
            reason = string.Empty;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MountActionRules.PickAttack: {action} ({reason})");
        }

        return action;
    }

    /// <summary>The jump, or the reason there is no action: a dodge only, a game press, or no press.</summary>
    private static MountActionKind PickOther(MountActionInput input, bool takeJump, bool takeDodge, out string reason)
    {
        MountActionKind action = takeJump ? MountActionKind.Jump : MountActionKind.None;
        if (takeJump)
        {
            reason = Jump;
        }
        else if (takeDodge)
        {
            reason = DodgeOnly;
        }
        else
        {
            reason = input.AnyPress ? Game : NoPress;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MountActionRules.PickOther: {action} ({reason})");
        }

        return action;
    }

    /// <summary>
    ///     The attack a heavy press fires, among <paramref name="count" /> attacks: the attacks after the light one in
    ///     turn, starting again after the last. Expected outcome: index 1..count-1 after <paramref name="last" />; the
    ///     light attack (0) when the mount has only one attack; -1 for none.
    /// </summary>
    internal static int NextHeavy(int count, int last)
    {
        int result;
        if (count <= 0)
        {
            result = -1;
        }
        else if (count == 1)
        {
            result = LightIndex;
        }
        else
        {
            result = last >= 1 && last < count - 1 ? last + 1 : 1;
        }

        // Stryker disable once all : only decides whether the debug line is written
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MountActionRules.NextHeavy(count={count}, last={last}) -> {result}");
        }

        return result;
    }

    /// <summary>
    ///     The attack an own-keys press fires, among <paramref name="count" /> attacks. Expected outcome: secondary =
    ///     the second attack (index 1; the light attack when the mount has only one attack, like
    ///     <see cref="NextHeavy" />); tertiary = the third attack (index 2), -1 when the mount has fewer than three; -1
    ///     for any other kind or no attacks.
    /// </summary>
    internal static int OwnKeyIndex(MountActionKind kind, int count)
    {
        int result = -1;
        if (kind == MountActionKind.SecondaryAttack && count >= SecondIndex + 1)
        {
            result = SecondIndex;
        }

        if (kind == MountActionKind.SecondaryAttack && count == 1)
        {
            result = LightIndex;
        }

        if (kind == MountActionKind.TertiaryAttack && count >= ThirdIndex + 1)
        {
            result = ThirdIndex;
        }

        // Stryker disable once all : only decides whether the debug line is written
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"MountActionRules.OwnKeyIndex(kind={kind}, count={count}) -> {result}");
        }

        return result;
    }
}
