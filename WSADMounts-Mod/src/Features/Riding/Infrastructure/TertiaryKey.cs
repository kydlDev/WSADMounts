// TertiaryKey.cs - the mod's own Tertiary Attack Key

using KydlCore.Common;
using WSADMounts.Configuration;
using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Infrastructure;

/// <summary>
///     The mod's own Tertiary Attack Key (own-keys style, user 2026-12-09). The game's controls reach
///     Player.SetControls from the physics step while a key-down only lasts one frame, so <see cref="Poll" />
///     (Plugin.Update, every frame) remembers a press until the next control frame takes it with <see cref="Take" />.
/// </summary>
internal static class TertiaryKey
{
    /// <summary>A press is remembered and not used yet (the patch returns at once without a press).</summary>
    internal static bool Pending { get; private set; }

    /// <summary>
    ///     Every frame: remembers the key press while the own-keys style and Enable Mount Attack are on, forgets it
    ///     otherwise. Expected outcome: true while a press is remembered.
    /// </summary>
    internal static bool Poll()
    {
        // only while the local player rides a saddle: a press on foot must not wait for the next ride
        bool active = RidingFeature.TertiaryKeyActive && Player.m_localPlayer != null &&
                      Player.m_localPlayer.GetDoodadController() is Sadle;
        if (active && ModSettings.TertiaryAttackKey.Value.IsDown())
        {
            Pending = true;
        }
        else if (!active)
        {
            Pending = false;
        }

        // nothing else to do: every other case needs no action
        bool result = Pending;
        if (ModLog.IsDue("TertiaryKey.Poll", LogPace.Rare))
        {
            ModLog.Verbose($"TertiaryKey.Poll: key active {active}, press remembered {result} (one sample every 10 s)");
        }

        {
            bool returnedAt41 = result;
            if (RuleLog.IsOn())
            {
                ModLog.Every("TertiaryKey.Poll:41", LogPace.Often,
                    $"TertiaryKey.Poll: returns {returnedAt41} (line 41)");
            }

            return returnedAt41;
        }
    }

    /// <summary>
    ///     The press the control frame uses; it is used up. Expected outcome: true when a press was remembered.
    /// </summary>
    internal static bool Take()
    {
        bool result = Pending;
        Pending = false;
        if (result)
        {
            ModLog.Verbose(
                $"TertiaryKey.Take: the Tertiary Attack Key press is used by this control frame " +
                $"(key {ModSettings.TertiaryAttackKey?.Value})");
        }

        {
            bool returnedAt58 = result;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"TertiaryKey.Take: returns {returnedAt58} (line 58)");
            }

            return returnedAt58;
        }
    }
}
