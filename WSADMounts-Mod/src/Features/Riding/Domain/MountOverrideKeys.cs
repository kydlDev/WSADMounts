// MountOverrideKeys.cs - the naming rules of the per-mount settings

using System;
using System.Collections.Generic;
using WSADMounts.Core;

namespace WSADMounts.Features.Riding.Domain;

/// <summary>
///     Pure naming rules of the per-mount settings: the config section and the entry names that hold the choices for
///     one mount prefab, and how the list of mounts ([Mounts] AdjustedMounts) is read. No game types, so the unit tests
///     reach all of it. Every listed mount has its own section "Mount - &lt;prefab&gt;".
/// </summary>
internal static class MountOverrideKeys
{
    /// <summary>The start of every section name that holds the choices for one mount.</summary>
    internal const string SectionPrefix = "Mount - ";

    /// <summary>The longest prefab name that is accepted (a config section name stays readable).</summary>
    internal const int MaxNameLength = 80;

    /// <summary>The entry that switches every part of the mod off for the mount.</summary>
    internal const string DisableAllKey = "Disable All";

    /// <summary>The entry that switches the custom controls off for the mount.</summary>
    internal const string ControlsKey = "Disable Custom Controls";

    /// <summary>The entry that switches the mount jump off for the mount.</summary>
    internal const string JumpKey = "Disable Mount Jump";

    /// <summary>The entry that switches the mount attack off for the mount.</summary>
    internal const string AttackKey = "Disable Mount Attack";

    /// <summary>The entry that switches the faster sprint off for the mount.</summary>
    internal const string SprintKey = "Disable Mount Sprint";

    private const string CloneSuffix = "(Clone)";

    private static readonly char[] Forbidden = { '[', ']', '=', ',', ';', '\n', '\r', '\t', '\\' };

    /// <summary>The config section of a mount: "Mount - Lox".</summary>
    internal static string SectionOf(string prefab)
    {
        string section = SectionPrefix + (prefab ?? string.Empty).Trim();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MountOverrideKeys.SectionOf", LogPace.Often,
                $"MountOverrideKeys.SectionOf(prefab={prefab}): returns {section}");
        }

        return section;
    }

    /// <summary>
    ///     Can this text be the name of a mount prefab? A single word without the characters a config section or list
    ///     cannot hold.
    /// </summary>
    internal static bool IsValidName(string name)
    {
        string n = name == null ? string.Empty : name.Trim();
        bool valid = n.Length > 0 && n.Length <= MaxNameLength && n.IndexOfAny(Forbidden) < 0 && n.IndexOf(' ') < 0;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MountOverrideKeys.IsValidName", LogPace.Often,
                $"MountOverrideKeys.IsValidName: returns {valid} for '{n}'");
        }

        return valid;
    }

    /// <summary>
    ///     The mounts of the list entry, in the order they were typed; invalid names and repeats (any letter case) are
    ///     dropped. Commas and semicolons separate the names.
    /// </summary>
    internal static List<string> ParseList(string csv)
    {
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(csv))
        {
            foreach (string part in csv.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string name = part.Trim();
                if (IsValidName(name) && seen.Add(name))
                {
                    names.Add(name);
                }
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MountOverrideKeys.ParseList", LogPace.Often,
                $"MountOverrideKeys.ParseList(csv={csv}): returns {names.Count} name(s)");
        }

        return names;
    }

    /// <summary>The prefab name of a game object name: "Lox(Clone)" is "Lox".</summary>
    internal static string NameOf(string objectName)
    {
        string name = (objectName ?? string.Empty).Trim();
        if (name.EndsWith(CloneSuffix, StringComparison.Ordinal))
        {
            name = name.Substring(0, name.Length - CloneSuffix.Length).TrimEnd();
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MountOverrideKeys.NameOf", LogPace.Often,
                $"MountOverrideKeys.NameOf(objectName={objectName}): returns {name}");
        }

        return name;
    }
}
