// MountOverride.cs - what the player chose for one mount prefab: all of the mod off, or single parts off

using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     The choices of the config section "Mount - &lt;prefab&gt;": Disable All switches every part of WSADMounts off
///     for that mount; otherwise each "Disable ..." box switches one part off. The default value (no section) disables
///     nothing.
/// </summary>
internal readonly record struct MountOverride
{
    internal MountOverride(bool disableAll, bool noControls, bool noJump, bool noAttack, bool noSprint)
    {
        DisableAll = disableAll;
        NoControls = noControls;
        NoJump = noJump;
        NoAttack = noAttack;
        NoSprint = noSprint;

        if (RuleLog.Take("MountOverride.ctor", LogPace.Often))
        {
            RuleLog.Verbose(
                $"MountOverride: disableAll={disableAll}, controls off={noControls}, jump off={noJump}, attack " +
                $"off={noAttack}, sprint off={noSprint} (one sample every 2 s)");
        }
    }

    /// <summary>Every part of the mod is off for this mount.</summary>
    internal bool DisableAll { get; }

    /// <summary>The custom controls are off for this mount.</summary>
    internal bool NoControls { get; }

    /// <summary>The mount jump is off for this mount.</summary>
    internal bool NoJump { get; }

    /// <summary>The mount attack is off for this mount.</summary>
    internal bool NoAttack { get; }

    /// <summary>The faster sprint is off for this mount.</summary>
    internal bool NoSprint { get; }

    /// <summary>Expected outcome: true unless Disable All or the box of this part is on.</summary>
    internal bool Allows(MountFunction function)
    {
        bool allowed = !DisableAll && !IsOff(function);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MountOverride.Allows", LogPace.Often,
                $"MountOverride.Allows({function}): returns {allowed}");
        }

        return allowed;
    }

    private bool IsOff(MountFunction function)
    {
        bool off = function switch
        {
            MountFunction.Controls => NoControls,
            MountFunction.Jump => NoJump,
            MountFunction.Attack => NoAttack,
            MountFunction.Sprint => NoSprint,
            _ => false
        };
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MountOverride.IsOff", LogPace.Often, $"MountOverride.IsOff({function}): returns {off}");
        }

        return off;
    }
}
