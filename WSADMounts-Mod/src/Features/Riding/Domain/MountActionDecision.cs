// MountActionDecision.cs - the mount-action rule's answer: what the mount does and which presses to hide

using System;
using System.Collections.Generic;
using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     The answer of <see cref="MountActionRules.Decide" />: what the mount does, and which presses the mod takes away
///     from the game. A press the mod keeps reaches the game, which dismounts the rider on it (vanilla
///     Player.SetControls).
/// </summary>
internal readonly struct MountActionDecision : IEquatable<MountActionDecision>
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

        if (RuleLog.Due("MountActionDecision.ctor", LogPace.Often))
        {
            RuleLog.Verbose(
                $"MountActionDecision: action={action}, takeJump={takeJump}, takeAttack={takeAttack}, " +
                $"takeSecondary={takeSecondary}, takeDodge={takeDodge}, reason={reason}, " +
                $"takeTertiary={takeTertiary} (one sample every 2 s)");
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

    /// <summary>Same values in every field (value equality).</summary>
    public bool Equals(MountActionDecision other)
    {
        bool same = EqualityComparer<MountActionKind>.Default.Equals(Action, other.Action) &&
                    EqualityComparer<bool>.Default.Equals(TakeJump, other.TakeJump) &&
                    EqualityComparer<bool>.Default.Equals(TakeAttack, other.TakeAttack) &&
                    EqualityComparer<bool>.Default.Equals(TakeSecondary, other.TakeSecondary) &&
                    EqualityComparer<bool>.Default.Equals(TakeDodge, other.TakeDodge) &&
                    EqualityComparer<bool>.Default.Equals(TakeTertiary, other.TakeTertiary) &&
                    EqualityComparer<string>.Default.Equals(Reason, other.Reason);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MountActionDecision.Equals", LogPace.Often,
                $"MountActionDecision.Equals: {same} (this={this}, other={other})");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is MountActionDecision other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MountActionDecision.Equals(object)", LogPace.Often,
                $"MountActionDecision.Equals(object): {same} (obj={obj})");
        }

        return same;
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + EqualityComparer<MountActionKind>.Default.GetHashCode(Action);
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(TakeJump);
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(TakeAttack);
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(TakeSecondary);
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(TakeDodge);
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(TakeTertiary);
            hash = hash * 31 + EqualityComparer<string>.Default.GetHashCode(Reason);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("MountActionDecision.GetHashCode", LogPace.Often,
                    $"MountActionDecision.GetHashCode: {hash} (this={this})");
            }

            return hash;
        }
    }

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
