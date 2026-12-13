// TertiaryKey.cs - the mod's own Tertiary Attack Key

using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using KydlCore.Common;
using UnityEngine;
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
    private static bool _heldRaw, _heldGame;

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
        else
        {
            LogIgnoredPress(active);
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
    private static void LogIgnoredPress(bool active)
    {
        ModLog.Every("TertiaryKey.LogIgnoredPress", LogPace.Rare, $"LogIgnoredPress: key active {active}");
        bool ignored = !active && ModSettings.TertiaryAttackKey != null && RidingFeature.AttackOn &&
                       ModSettings.TertiaryAttackKey.Value.IsDown();
        if (ignored)
        {
            ModLog.Verbose($"TertiaryKey.Poll: key {ModSettings.TertiaryAttackKey.Value.MainKey} went down but " +
                           $"is ignored (own-keys style {RidingFeature.AttackStyle == MountAttackStyle.OwnKeys}, " +
                           $"local player {Player.m_localPlayer != null}, " +
                           $"controller {Player.m_localPlayer?.GetDoodadController()})");
        }
    }

    /// <summary>
    ///     Reads the key's HELD state from Unity's raw input and from the game's own input (ZInput) every frame and
    ///     finds the press as the change from not held to held, as the game does for its own attack buttons (user
    ///     2026-12-09: both "went down this frame" states missed presses while the mount moved, the held state does
    ///     not depend on which frame the press fell in). Expected outcome: true on the frame the key goes down;
    ///     <paramref name="source" /> says which state saw it. A key already held when the ride starts is not a press
    ///     (<paramref name="track" /> only, while no ride is active).
    /// </summary>
    private static bool KeyDown(KeyboardShortcut shortcut, bool track, out string source)
    {
        source = "";
        KeyCode key = shortcut.MainKey;
        if (key == KeyCode.None)
        {
            ModLog.Every("TertiaryKey.KeyDown", LogPace.Rare, $"KeyDown: returns false, key {key} is not set");
            return false;
        }

        bool mods = ModifiersHeld(shortcut);
        bool raw = mods && Input.GetKey(key), game = mods && ZInput.GetKey(key, false);
        bool rawDown = mods && shortcut.IsDown(), gameDown = mods && ZInput.GetKeyDown(key, false);
        TrackHeld(key, raw, game, out bool edgeRaw, out bool edgeGame);
        if (track)
        {
            ModLog.Every("TertiaryKey.KeyDown", LogPace.Rare,
                $"KeyDown: returns false, no ride (track {track}, key {key} held: Unity {raw}, game {game})");
            return false;
        }

        source = SeenBy(rawDown, gameDown, edgeRaw, edgeGame);
        bool pressed = source.Length > 0;
        ModLog.Every("TertiaryKey.KeyDown", LogPace.Rare, $"KeyDown: returns {pressed} (seen by: {source})");
        return pressed;
    }

    /// <summary>
    ///     Remembers the held states of this frame and finds the change from not held to held. Expected outcome:
    ///     <paramref name="edgeRaw" /> / <paramref name="edgeGame" /> are true on the frame the state went down.
    /// </summary>
    private static void TrackHeld(KeyCode key, bool raw, bool game, out bool edgeRaw, out bool edgeGame)
    {
        if (raw != _heldRaw || game != _heldGame)
        {
            ModLog.Verbose($"TertiaryKey.Poll: key {key} held: Unity input {raw}, game input {game}");
        }

        edgeRaw = raw && !_heldRaw;
        edgeGame = game && !_heldGame;
        _heldRaw = raw;
        _heldGame = game;
    }

    /// <summary>
    ///     Every modifier of the shortcut is held (Unity or game input). Expected outcome: true without modifiers.
    /// </summary>
    private static bool ModifiersHeld(KeyboardShortcut shortcut)
    {
        bool all = shortcut.Modifiers.All(m => Input.GetKey(m) || ZInput.GetKey(m, false));
        ModLog.Every("TertiaryKey.ModifiersHeld", LogPace.Rare, $"ModifiersHeld: returns {all} ({shortcut})");
        return all;
    }

    /// <summary>
    ///     Which of the four states saw the press, joined with " + ". Expected outcome: empty text when none did.
    /// </summary>
    private static string SeenBy(bool rawDown, bool gameDown, bool edgeRaw, bool edgeGame)
    {
        List<string> seen = new();
        AddIf(seen, rawDown, "Unity key-down");
        AddIf(seen, gameDown, "game key-down");
        AddIf(seen, edgeRaw, "Unity held");
        AddIf(seen, edgeGame, "game held");
        string text = string.Join(" + ", seen.ToArray());
        ModLog.Every("TertiaryKey.SeenBy", LogPace.Rare, $"SeenBy: returns '{text}' ({seen.Count} state(s))");
        return text;
    }

    private static void AddIf(List<string> list, bool condition, string name)
    {
        ModLog.Every("TertiaryKey.AddIf", LogPace.Rare, $"AddIf: '{name}' seen {condition}, {list.Count} before");
        if (condition)
        {
            list.Add(name);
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
