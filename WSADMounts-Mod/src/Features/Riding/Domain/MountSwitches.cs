// MountSwitches.cs - the player's switches that decide the mount actions

using System;
using System.Collections.Generic;
using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     The player's switches that decide the mount actions (D-037), each already combined with Enable Mod: [General]
///     Enable Mount Jump, Enable Mount Attack and Enable Custom Controls (dodge never dismounts while the custom
///     controls are on), plus [General] Mount Attack Keys.
/// </summary>
internal readonly struct MountSwitches : IEquatable<MountSwitches>
{
    internal MountSwitches(bool jump, bool attack, bool controls, MountAttackStyle attackStyle = MountAttackStyle.Cycle)
    {
        JumpOn = jump;
        AttackOn = attack;
        ControlsOn = controls;
        AttackStyle = attackStyle;

        if (RuleLog.Due("MountSwitches.ctor", LogPace.Often))
        {
            RuleLog.Verbose(
                $"MountSwitches: jump={jump}, attack={attack}, controls={controls}, attackStyle={attackStyle} (one " +
                $"sample every 2 s)");
        }
    }

    /// <summary>Mount jump is on.</summary>
    internal bool JumpOn { get; }

    /// <summary>Mount attack is on.</summary>
    internal bool AttackOn { get; }

    /// <summary>The player's custom controls are on.</summary>
    internal bool ControlsOn { get; }

    /// <summary>How the keys of a mount with several attacks work.</summary>
    internal MountAttackStyle AttackStyle { get; }

    /// <summary>Same values in every field (value equality).</summary>
    public bool Equals(MountSwitches other)
    {
        bool same = EqualityComparer<bool>.Default.Equals(JumpOn, other.JumpOn) &&
                    EqualityComparer<bool>.Default.Equals(AttackOn, other.AttackOn) &&
                    EqualityComparer<bool>.Default.Equals(ControlsOn, other.ControlsOn) &&
                    EqualityComparer<MountAttackStyle>.Default.Equals(AttackStyle, other.AttackStyle);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MountSwitches.Equals", LogPace.Often,
                $"MountSwitches.Equals: {same} (this={this}, other={other})");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is MountSwitches other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MountSwitches.Equals(object)", LogPace.Often,
                $"MountSwitches.Equals(object): {same} (obj={obj})");
        }

        return same;
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(JumpOn);
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(AttackOn);
            hash = hash * 31 + EqualityComparer<bool>.Default.GetHashCode(ControlsOn);
            hash = hash * 31 + EqualityComparer<MountAttackStyle>.Default.GetHashCode(AttackStyle);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("MountSwitches.GetHashCode", LogPace.Often,
                    $"MountSwitches.GetHashCode: {hash} (this={this})");
            }

            return hash;
        }
    }

    public override string ToString()
    {
        {
            string returnedAt40 =
                $"jumpOn={JumpOn} attackOn={AttackOn} controlsOn={ControlsOn} attackStyle={AttackStyle}";
            if (RuleLog.IsOn())
            {
                RuleLog.Every("MountSwitches.ToString:40", LogPace.Often,
                    $"MountSwitches.ToString: returns {returnedAt40} (line 40)");
            }

            return returnedAt40;
        }
    }
}
