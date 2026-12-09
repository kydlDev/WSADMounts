// TertiaryKey.cs - the mod's own Tertiary Attack Key

using System.Collections.Generic;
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
        string source = null;
        bool down = ModSettings.TertiaryAttackKey != null &&
                    KeyDown(ModSettings.TertiaryAttackKey.Value, !active, out source);
        if (active && down)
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
    ///     Reads the key's HELD state from Unity's raw input and from the game's own input (ZInput) every frame and
    ///     finds the press as the change from not held to held, as the game does for its own attack buttons (user
    ///     2026-12-09: both "went down this frame" states missed presses while the mount moved, the held state does
    ///     not depend on which frame the press fell in). Expected outcome: true on the frame the key goes down;
    ///     <paramref name="source" /> says which state saw it. A key already held when the ride starts is not a press
    ///     (<paramref name="track" /> only, while no ride is active).
    /// </summary>
    private static bool KeyDown(BepInEx.Configuration.KeyboardShortcut shortcut, bool track, out string source)
    {
        source = "";
        UnityEngine.KeyCode key = shortcut.MainKey;
        if (key == UnityEngine.KeyCode.None)
        {
            ModLog.Every("TertiaryKey.KeyDown", LogPace.Rare, $"KeyDown: returns false, key {key} is not set");
            return false;
        }

        bool raw = UnityEngine.Input.GetKey(key), game = ZInput.GetKey(key, false);
        bool rawDown = shortcut.IsDown(), gameDown = ZInput.GetKeyDown(key, false);
        foreach (UnityEngine.KeyCode modifier in shortcut.Modifiers)
        {
            bool held = UnityEngine.Input.GetKey(modifier) || ZInput.GetKey(modifier, false);
            raw = raw && held;
            game = game && held;
            rawDown = rawDown && held;
            gameDown = gameDown && held;
        }

        if (raw != _heldRaw || game != _heldGame)
        {
            ModLog.Verbose($"TertiaryKey.Poll: key {key} held: Unity input {raw}, game input {game}");
        }

        bool edgeRaw = raw && !_heldRaw, edgeGame = game && !_heldGame;
        _heldRaw = raw;
        _heldGame = game;
        if (track)
        {
            ModLog.Every("TertiaryKey.KeyDown", LogPace.Rare,
                $"KeyDown: returns false, no ride (track {track}, key {key} held: Unity {raw}, game {game})");
            return false;
        }

        List<string> seen = new();
        if (rawDown)
        {
            seen.Add("Unity key-down");
        }

        if (gameDown)
        {
            seen.Add("game key-down");
        }

        if (edgeRaw)
        {
            seen.Add("Unity held");
        }

        if (edgeGame)
        {
            seen.Add("game held");
        }

        source = string.Join(" + ", seen.ToArray());
        bool pressed = seen.Count > 0;
        ModLog.Every("TertiaryKey.KeyDown", LogPace.Rare, $"KeyDown: returns {pressed} (seen by: {source})");
        return pressed;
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
