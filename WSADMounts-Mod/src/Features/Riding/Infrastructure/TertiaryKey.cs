// TertiaryKey.cs - the mod's own Tertiary Attack Key

using KydlCore.Common;
using WSADMounts.Configuration;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Domain;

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
        if (active)
        {
            LogHeldChanges(ModSettings.TertiaryAttackKey.Value);
        }

        if (active && KeyDown(ModSettings.TertiaryAttackKey.Value, out string source))
        {
            Pending = true;
            ModLog.Verbose($"TertiaryKey.Poll: key {ModSettings.TertiaryAttackKey.Value.MainKey} went down " +
                           $"({source}), press remembered for the next control frame");
        }
        else if (!active && ModSettings.TertiaryAttackKey != null && RidingFeature.AttackOn &&
                 ModSettings.TertiaryAttackKey.Value.IsDown())
        {
            // a press that is not used: says why (own-keys style off, or no saddle controller this frame)
            ModLog.Verbose($"TertiaryKey.Poll: key {ModSettings.TertiaryAttackKey.Value.MainKey} went down but " +
                           $"is ignored (own-keys style {RidingFeature.AttackStyle == MountAttackStyle.OwnKeys}, " +
                           $"local player {Player.m_localPlayer != null}, " +
                           $"controller {Player.m_localPlayer?.GetDoodadController()})");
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

    private static bool _heldRaw, _heldGame;

    /// <summary>
    ///     The key went down this frame, by Unity's raw key state or by the game's own input (ZInput, the state its
    ///     own attack buttons use; user 2026-12-09: the raw state alone missed presses while the mount moved).
    ///     Expected outcome: true on a press; <paramref name="source" /> says which state saw it.
    /// </summary>
    private static bool KeyDown(BepInEx.Configuration.KeyboardShortcut shortcut, out string source)
    {
        source = "";
        UnityEngine.KeyCode key = shortcut.MainKey;
        if (key == UnityEngine.KeyCode.None)
        {
            return false;
        }

        bool raw = shortcut.IsDown();
        bool game = ZInput.GetKeyDown(key);
        foreach (UnityEngine.KeyCode modifier in shortcut.Modifiers)
        {
            game = game && ZInput.GetKey(modifier);
        }

        source = raw && game ? "Unity and game input" : raw ? "Unity input only" : "game input only";
        return raw || game;
    }

    /// <summary>Logs when the key is seen held or released, by each input state (finds a state that misses it).</summary>
    private static void LogHeldChanges(BepInEx.Configuration.KeyboardShortcut shortcut)
    {
        UnityEngine.KeyCode key = shortcut.MainKey;
        if (key == UnityEngine.KeyCode.None)
        {
            return;
        }

        bool raw = UnityEngine.Input.GetKey(key), game = ZInput.GetKey(key);
        if (raw != _heldRaw || game != _heldGame)
        {
            ModLog.Verbose($"TertiaryKey.Poll: key {key} held: Unity input {raw}, game input {game}");
            _heldRaw = raw;
            _heldGame = game;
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
                $"(key {ModSettings.TertiaryAttackKey?.Value})");
        }

        return result;
    }
}
