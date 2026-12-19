// TertiaryKey.cs - the mod's own Tertiary Attack Key

using KydlCore.Common;
using WSADMounts.Configuration;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Domain;

namespace WSADMounts.Features.Riding.Infrastructure;

/// <summary>
///     The mod's Tertiary Attack Key (own-keys style, user 2026-12-09), read through KydlCore's KyKey (user
///     2026-12-18: a mod must not decide how its key is read). The game's controls reach Player.SetControls from the
///     physics step while a key-down only lasts one frame, so <see cref="Poll" /> (Plugin.Update, every frame)
///     remembers a press until the next control frame takes it with <see cref="Take" />.
/// </summary>
internal static class TertiaryKey
{
    /// <summary>A press is remembered and not used yet (the patch returns at once without a press).</summary>
    internal static bool Pending { get; private set; }

    /// <summary>
    ///     Every frame: remembers the key press while the own-keys style and Enable Mount Attack are on and the player
    ///     rides a saddle, forgets it otherwise. Expected outcome: true while a press is remembered.
    /// </summary>
    internal static bool Poll()
    {
        // only while the local player rides a saddle: a press on foot must not wait for the next ride
        bool active = RidingFeature.TertiaryKeyActive && Player.m_localPlayer != null &&
                      Player.m_localPlayer.GetDoodadController() is Sadle;
        bool down = ModSettings.TertiaryAttackKey != null && ModSettings.TertiaryAttackKey.Pressed();
        if (active && down)
        {
            Pending = true;
            ModLog.Verbose($"TertiaryKey.Poll: key {ModSettings.TertiaryAttackKey.Shown} went down, " +
                           "press remembered for the next control frame");
        }
        else
        {
            LogIgnoredPress(active, down);
        }

        if (!active)
        {
            Pending = false;
        }

        bool result = Pending;
        if (ModLog.IsDue("TertiaryKey.Poll", LogPace.Rare))
        {
            ModLog.Verbose($"TertiaryKey.Poll: key active {active}, press remembered {result} (one sample every 10 s)");
        }

        return result;
    }

    /// <summary>
    ///     A press that is not used says why (own-keys style off, or no saddle controller this frame). Expected
    ///     outcome: nothing is logged while the key is not pressed or the press is used.
    /// </summary>
    private static void LogIgnoredPress(bool active, bool down)
    {
        ModLog.Every("TertiaryKey.LogIgnoredPress", LogPace.Rare, $"LogIgnoredPress: key active {active}, down {down}");
        bool ignored = !active && down && RidingFeature.AttackOn;
        if (ignored)
        {
            ModLog.Verbose($"TertiaryKey.Poll: key {ModSettings.TertiaryAttackKey.Shown} went down but " +
                           $"is ignored (own-keys style {RidingFeature.AttackStyle == MountAttackStyle.OwnKeys}, " +
                           $"local player {Player.m_localPlayer != null}, " +
                           $"controller {Player.m_localPlayer?.GetDoodadController()})");
        }
    }

    /// <summary>
    ///     Remembers a press as if the key went down (TestLab: it fakes the game's buttons, not Unity's key state).
    ///     Expected outcome: true when the press is now remembered, false while the Tertiary Attack Key is not active.
    /// </summary>
    internal static bool RememberTestPress()
    {
        bool active = RidingFeature.TertiaryKeyActive && Player.m_localPlayer != null &&
                      Player.m_localPlayer.GetDoodadController() is Sadle;
        if (active)
        {
            Pending = true;
        }

        ModLog.Info($"TertiaryKey.RememberTestPress: key active {active}, press remembered {Pending}");
        return active;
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
                $"(key {ModSettings.TertiaryAttackKey?.Shown})");
        }

        return result;
    }
}
