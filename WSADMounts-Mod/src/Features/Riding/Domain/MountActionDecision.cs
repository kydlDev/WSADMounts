// MountActionDecision.cs - the mount-action rule's answer: what the mount does and which presses to hide

using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     The answer of <see cref="MountActionRules.Decide" />: what the mount does, and which presses the mod takes away
///     from the game. A press the mod keeps reaches the game, which dismounts the rider on it (vanilla
///     Player.SetControls).
/// </summary>
internal readonly record struct MountActionDecision
{
    internal MountActionDecision(MountActionKind action, bool takeJump, bool takeAttack, bool takeSecondary,
        bool takeDodge, string reason,
        bool takeTertiary = false)
    {
        Action = action;
        TakeJump = takeJump;
        TakeAttack = takeAttack;
        TakeSecondary = takeSecondary;
        TakeDodge = takeDodge;
        Reason = reason;
        TakeTertiary = takeTertiary;

        if (RuleLog.Take("MountActionDecision.ctor", LogPace.Often))
        {
            RuleLog.Verbose(
                $"MountActionDecision: action={action}, takeJump={takeJump}, takeAttack={takeAttack}, " +
                $"takeSecondary={takeSecondary}, takeDodge={takeDodge}, reason={reason}, takeTertiary={takeTertiary} " +
                $"(one sample every 2 s)");
        }
    }

    /// <summary>What the mount does.</summary>
    internal MountActionKind Action { get; }

    /// <summary>The mod takes the jump press (it does not dismount).</summary>
    internal bool TakeJump { get; }

    /// <summary>The mod takes the attack press (no dismount, the rider does not swing).</summary>
    internal bool TakeAttack { get; }

    /// <summary>The mod takes the secondary attack press.</summary>
    internal bool TakeSecondary { get; }

    /// <summary>The mod takes the dodge press.</summary>
    internal bool TakeDodge { get; }

    /// <summary>
    ///     The mod uses the press of its own Tertiary Attack Key (nothing to take from the game: the game has no such
    ///     button).
    /// </summary>
    internal bool TakeTertiary { get; }

    /// <summary>The branch that decided (for the log).</summary>
    internal string Reason { get; }

    /// <summary>
    ///     Whether the mod takes a press away from the game (the game would otherwise dismount the rider on it).
    /// </summary>
    internal bool AnyTaken => TakeJump || TakeAttack || TakeSecondary || TakeDodge;

    public override string ToString()
    {
        string text =
            $"action={Action} take(jump={TakeJump} attack={TakeAttack} secondary={TakeSecondary} dodge={TakeDodge} " +
            $"tertiary={TakeTertiary}) reason={Reason}";
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MountActionDecision.ToString", LogPace.Often, $"MountActionDecision.ToString: {text}");
        }

        return text;
    }
}
