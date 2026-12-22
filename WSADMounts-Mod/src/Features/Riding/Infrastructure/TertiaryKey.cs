// TertiaryKey.cs - the mod's own Tertiary Attack Key

using KydlCore.Common;
using WSADMounts.Configuration;
using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Infrastructure;

/// <summary>
///     The mod's Tertiary Attack Key (own-keys style, user 2026-12-09), read through KydlCore's KyKey (user 2026-12-18:
///     a mod must not decide how its key is read). The game's controls reach Player.SetControls from the physics step
///     while a key-down only lasts one frame, so the key REMEMBERS a press (KyKey.Remembered, user 2026-12-19: this
///     mod's way, now part of KyKey) until the next control frame takes it with <see cref="Take" />.
/// </summary>
internal static class TertiaryKey
{
    /// <summary>A press is remembered and not used yet (the patch returns at once without a press).</summary>
    internal static bool Pending => ModSettings.TertiaryAttackKey != null && ModSettings.TertiaryAttackKey.Pending;

    /// <summary>
    ///     Tells the key when a press counts: while the own-keys style and Enable Mount Attack are on and the local
    ///     player rides a saddle (a press on foot must not wait for the next ride). Called once after the settings are
    ///     bound. Expected outcome: the key remembers.
    /// </summary>
    internal static void Register()
    {
        ModSettings.TertiaryAttackKey.Context("riding").Remembered(Active);
        ModLog.Verbose(
            $"TertiaryKey.Register: key {ModSettings.TertiaryAttackKey.Id} remembers a press while a saddle is ridden");
    }

    /// <summary>
    ///     Does a press count now (own-keys style on, local player on a saddle)? Expected outcome: false on foot.
    /// </summary>
    internal static bool Active()
    {
        bool active = RidingFeature.TertiaryKeyActive && Player.m_localPlayer != null &&
                      Player.m_localPlayer.GetDoodadController() is Sadle;
        if (RuleLog.IsOn())
        {
            ModLog.Every("TertiaryKey.Active", LogPace.Rare, $"TertiaryKey.Active: returns {active}");
        }

        return active;
    }

    /// <summary>
    ///     Makes the key behave as if it went down (TestLab: it fakes the game's buttons, not Unity's key state).
    ///     Expected outcome: true when the press counts now, false while the Tertiary Attack Key is not active.
    /// </summary>
    internal static bool RememberTestPress()
    {
        bool active = Active();
        if (active)
        {
            ModSettings.TertiaryAttackKey.SimulatePress();
        }

        ModLog.Info($"TertiaryKey.RememberTestPress: key active {active}");
        return active;
    }

    /// <summary>
    ///     The press the control frame uses; it is used up. Expected outcome: true when a press was remembered.
    /// </summary>
    internal static bool Take()
    {
        bool result = ModSettings.TertiaryAttackKey != null && ModSettings.TertiaryAttackKey.Take();
        if (RuleLog.IsOn())
        {
            ModLog.Every("TertiaryKey.Take", LogPace.Rare, $"TertiaryKey.Take: returns {result}");
        }

        return result;
    }
}
