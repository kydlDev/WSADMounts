// MountActionInput.cs - the rider's presses in one control frame and the player's switches, copied out of the game

using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     The rider's presses in one control frame and the player's switches, copied out of the game (no game types, so
///     the rule is unit-tested). The presses are the game's button-down edges (Player.SetControls: jump, attack,
///     secondaryAttack, dodge).
/// </summary>
internal readonly record struct MountActionInput
{
    internal MountActionInput(bool jump, bool attack, bool secondary, bool dodge, MountSwitches switches,
        bool tertiary = false)
    {
        Jump = jump;
        Attack = attack;
        Secondary = secondary;
        Dodge = dodge;
        Switches = switches;
        Tertiary = tertiary;

        if (RuleLog.Due("MountActionInput.ctor", LogPace.Often))
        {
            RuleLog.Verbose(
                $"MountActionInput: jump={jump}, attack={attack}, secondary={secondary}, dodge={dodge}, " +
                $"switches={switches}, tertiary={tertiary} (one sample every 2 s)");
        }
    }

    /// <summary>The jump button was pressed (Space / controller jump).</summary>
    internal bool Jump { get; }

    /// <summary>The attack button was pressed.</summary>
    internal bool Attack { get; }

    /// <summary>The secondary attack button was pressed.</summary>
    internal bool Secondary { get; }

    /// <summary>The dodge button was pressed.</summary>
    internal bool Dodge { get; }

    /// <summary>Which parts of the mod are on for this player.</summary>
    internal MountSwitches Switches { get; }

    /// <summary>The mod's own Tertiary Attack Key was pressed (not a game button: the game never sees it).</summary>
    internal bool Tertiary { get; }

    /// <summary>Any of the five presses (the patch returns at once without one).</summary>
    internal bool AnyPress => Jump || AnyAttack || Tertiary;

    private bool AnyAttack => Attack || Secondary || Dodge;

    public override string ToString()
    {
        {
            string returnedAt52 =
                $"jump={Jump} attack={Attack} secondary={Secondary} dodge={Dodge} tertiary={Tertiary} {Switches}";
            if (RuleLog.IsOn())
            {
                RuleLog.Every("MountActionInput.ToString:52", LogPace.Often,
                    $"MountActionInput.ToString: returns {returnedAt52} (line 52)");
            }

            return returnedAt52;
        }
    }
}
