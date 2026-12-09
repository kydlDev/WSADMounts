// BackwardWalkRules.cs - which look a back step shows, which clip plays and how the clip time steps on

using System;
using System.Collections.Generic;
using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     The look of a back step (D-032, D-035): <see cref="BackStepLook.ReversedWalk" /> plays the mount's own walk clip
///     backwards (any mount with a walk clip); <see cref="BackStepLook.BackwardWalk" /> plays the mod's hand-made
///     backward clip, which exists for the game's Lox, Asksvin and Moose only -
///     every other mount, and those three while their clip is missing from the bundle, show the reversed walk;
///     <see cref="BackStepLook.Moonwalk" /> plays no clip of the mod (the game's forward walk goes on). Pure: which
///     look, which clip, and the clip time stepping on (unit-tested).
/// </summary>
internal static class BackwardWalkRules
{
    /// <summary>A clip shorter than this (seconds) has no length: the phase stays 0.</summary>
    private const float MinClipLength = 0.0001f;

    /// <summary>The game's mounts that get a hand-made backward clip (prefab names, Valheim 1.0.30).</summary>
    internal static readonly string[] HandMadeMounts = { "Lox", "Asksvin", "Moose" };

    /// <summary>
    ///     The bundle asset name of a mount's hand-made backward clip: "WSADMounts_Lox_WalkBack". Expected outcome:
    ///     empty for other mounts.
    /// </summary>
    internal static string HandMadeClipName(string prefabName)
    {
        string name = PrefabName(prefabName);
        string result = Array.IndexOf(HandMadeMounts, name) >= 0 ? $"WSADMounts_{name}_WalkBack" : string.Empty;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"BackwardWalkRules.HandMadeClipName({prefabName}) -> '{result}'");
        }

        {
            string returnedAt33 = result;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BackwardWalkRules.HandMadeClipName:33", LogPace.Often,
                    $"BackwardWalkRules.HandMadeClipName: returns {returnedAt33} (line 33)");
            }

            return returnedAt33;
        }
    }

    /// <summary>
    ///     The look this mount shows for this style. Expected outcome: Moonwalk for the Moonwalk style; BackwardWalk
    ///     only when the style asks for it AND the mount's hand-made clip is loaded; ReversedWalk otherwise (the
    ///     ReversedWalk style, and the BackwardWalk fallback, D-035).
    /// </summary>
    internal static BackStepLook PickLook(BackwardAnimation style, bool handMadeClipLoaded)
    {
        BackStepLook result = BackStepLook.ReversedWalk;
        if (style == BackwardAnimation.Moonwalk)
        {
            result = BackStepLook.Moonwalk;
        }
        else if (style == BackwardAnimation.BackwardWalk && handMadeClipLoaded)
        {
            result = BackStepLook.BackwardWalk;
        }

        // nothing else to do: every other case needs no action
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"BackwardWalkRules.PickLook(style={style}, clip loaded={handMadeClipLoaded}) -> {result}");
        }

        {
            BackStepLook returnedAt58 = result;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BackwardWalkRules.PickLook:58", LogPace.Often,
                    $"BackwardWalkRules.PickLook: returns {returnedAt58} (line 58)");
            }

            return returnedAt58;
        }
    }

    /// <summary>
    ///     How fast the clip time runs for <see cref="NextPhase" /> (positive = backwards). ReversedWalk: the walk clip
    ///     backwards at the back-step speed factor; BackwardWalk: the hand-made clip forwards at its own speed (it is
    ///     made for the back step); Moonwalk plays no clip. Expected outcome: factor, -1 or 0.
    /// </summary>
    internal static float PlaybackRate(BackStepLook look, float backStepFactor)
    {
        float result = 0f;
        if (look == BackStepLook.ReversedWalk)
        {
            result = backStepFactor;
        }
        else if (look == BackStepLook.BackwardWalk)
        {
            result = -1f;
        }

        // nothing else to do: every other case needs no action
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"BackwardWalkRules.PlaybackRate({look}, factor {backStepFactor:0.##}) -> {result:0.##}");
        }

        {
            float returnedAt83 = result;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BackwardWalkRules.PlaybackRate:83", LogPace.Often,
                    $"BackwardWalkRules.PlaybackRate: returns {returnedAt83} (line 83)");
            }

            return returnedAt83;
        }
    }

    /// <summary>
    ///     The plain walk clip among the animator's clips: "walk" itself (any case, a " (n)" / "_n" copy suffix
    ///     allowed), else the first clip that starts with "walk" and is not a side / turn variant. Expected outcome:
    ///     its index, or -1 when there is none.
    /// </summary>
    internal static int PickWalkClip(IReadOnlyList<string> clipNames)
    {
        int exact = -1, loose = -1;
        for (int i = 0; clipNames != null && i < clipNames.Count; i++)
        {
            // Stryker disable once String : a null clip name never matches "walk", whatever text stands in for it
            string n = (clipNames[i] ?? string.Empty).Trim().ToLowerInvariant();
            bool variant = n.Contains("left") || n.Contains("right") || n.Contains("turn");
            if (exact < 0 && (n == "walk" || IsCopyOfWalk(n)))
            {
                exact = i;
            }
            else if (loose < 0 && n.StartsWith("walk", StringComparison.Ordinal) && !variant)
            {
                loose = i;
            }
            // nothing else to do: every other case needs no action
        }

        int result = exact >= 0 ? exact : loose;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"BackwardWalkRules.PickWalkClip({clipNames?.Count ?? 0} clips): exact {exact}, loose {loose} " +
                $"-> {result}");
        }

        {
            int returnedAt117 = result;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BackwardWalkRules.PickWalkClip:117", LogPace.Often,
                    $"BackwardWalkRules.PickWalkClip: returns {returnedAt117} (line 117)");
            }

            return returnedAt117;
        }
    }

    /// <summary>
    ///     The clip time one frame later, running BACKWARDS at `rate` (1 = the clip's own speed, negative = forwards),
    ///     wrapped into [0, length). Expected outcome: 0 for a clip without length.
    /// </summary>
    internal static float NextPhase(float phase, float deltaSeconds, float clipLength, float rate)
    {
        float result = 0f;
        if (clipLength > MinClipLength)
        {
            result = (phase - deltaSeconds * rate) % clipLength;
            if (result < 0f)
            {
                result += clipLength;
            }
        }

        if (RuleLog.Due("BackwardWalkRules.NextPhase", LogPace.Often))
        {
            RuleLog.Verbose(
                $"BackwardWalkRules.NextPhase: {phase:0.###} - {deltaSeconds:0.###} s x {rate:0.##} " +
                $"in {clipLength:0.###} s -> {result:0.###}");
        }

        {
            float returnedAt143 = result;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BackwardWalkRules.NextPhase:143", LogPace.Often,
                    $"BackwardWalkRules.NextPhase: returns {returnedAt143} (line 143)");
            }

            return returnedAt143;
        }
    }

    /// <summary>"Lox(Clone)" -> "Lox".</summary>
    internal static string PrefabName(string name)
    {
        string n = (name ?? string.Empty).Trim();
        int clone = n.IndexOf("(Clone)", StringComparison.Ordinal);
        string result = clone >= 0 ? n.Substring(0, clone).Trim() : n;
        if (RuleLog.Due("BackwardWalkRules.PrefabName", LogPace.Seldom))
        {
            RuleLog.Verbose($"BackwardWalkRules.PrefabName: {name} -> {result}");
        }

        {
            string returnedAt157 = result;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BackwardWalkRules.PrefabName:157", LogPace.Often,
                    $"BackwardWalkRules.PrefabName: returns {returnedAt157} (line 157)");
            }

            return returnedAt157;
        }
    }

    private static bool IsCopyOfWalk(string lowerName)
    {
        // Stryker disable once Equality : at length 4 the suffix is empty and IsCopySuffix("") is false, so > 4 and >=
        // 4 agree
        bool result = lowerName.Length > 4 && lowerName.StartsWith("walk", StringComparison.Ordinal) &&
                      IsCopySuffix(lowerName.Substring(4));
        if (RuleLog.Due("BackwardWalkRules.IsCopyOfWalk", LogPace.Seldom))
        {
            RuleLog.Verbose($"BackwardWalkRules.IsCopyOfWalk({lowerName}) -> {result}");
        }

        {
            bool returnedAt171 = result;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BackwardWalkRules.IsCopyOfWalk:171", LogPace.Often,
                    $"BackwardWalkRules.IsCopyOfWalk: returns {returnedAt171} (line 171)");
            }

            return returnedAt171;
        }
    }

    private static bool IsCopySuffix(string rest)
    {
        string digits = rest.Trim().TrimStart('_', '(', ' ').TrimEnd(')');
        // Stryker disable once Equality : an empty text never parses as a number, so > 0 and >= 0 agree
        bool result = digits.Length > 0 && digits.Length <= 3 && int.TryParse(digits, out _);
        if (RuleLog.Due("BackwardWalkRules.IsCopySuffix", LogPace.Seldom))
        {
            RuleLog.Verbose($"BackwardWalkRules.IsCopySuffix({rest}) -> {result}");
        }

        {
            bool returnedAt184 = result;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BackwardWalkRules.IsCopySuffix:184", LogPace.Often,
                    $"BackwardWalkRules.IsCopySuffix: returns {returnedAt184} (line 184)");
            }

            return returnedAt184;
        }
    }
}
