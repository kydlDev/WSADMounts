// MountSwitches.cs - the player's switches that decide the mount actions

using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     The player's switches that decide the mount actions (D-037), each already combined with Enable Mod: [General]
///     Enable Mount Jump, Enable Mount Attack and Enable Custom Controls (dodge never dismounts while the custom
///     controls are on), plus [General] Mount Attack Keys.
/// </summary>
internal readonly record struct MountSwitches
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
