// MountOverrides.cs - the per-mount choices: which parts of the mod act on which mount

using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using KydlCore.Common;
using WSADMounts.Configuration;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Domain;
using ConfigurationManagerAttributes = WSADMounts.Configuration.ConfigurationManagerAttributes;

namespace WSADMounts.Features.Riding.Infrastructure;

/// <summary>
///     The mounts the player listed in [Mounts] AdjustedMounts: each has its own config section "Mount -
///     &lt;prefab&gt;" (bound and removed here as the list changes) with Disable All and one Disable box per part of
///     the mod. The patches ask <see cref="Allows" /> for the mount in question; a mount that is not listed is treated
///     as before. Values are read from the entries at call time, so a change applies at once.
/// </summary>
internal static class MountOverrides
{
    private const int EntryCount = 5;

    // the first entry of a section gets this order, each next one one less
    private const int OrderTop = 1000;

    private static readonly Dictionary<string, MountEntries> Bound = new(StringComparer.OrdinalIgnoreCase);
    private static ConfigFile _config;

    /// <summary>How many mounts have a section now.</summary>
    internal static int Count => Bound.Count;

    /// <summary>
    ///     Once from ModSettings.Bind, after [Mounts] AdjustedMounts is bound and before the file is cleaned: binds the
    ///     sections of the listed mounts and follows later changes of the list. Expected outcome: the sections match
    ///     the list.
    /// </summary>
    internal static bool Initialize(ConfigFile config)
    {
        _config = config;
        ModSettings.AdjustedMounts.SettingChanged += (s, e) => Sync();
        int bound = Sync();
        bool matches = bound == MountOverrideKeys.ParseList(ModSettings.AdjustedMounts.Value).Count;
        ModLog.Verbose($"MountOverrides.Initialize: {bound} mount section(s) bound, matches the list {matches}");
        return matches;
    }

    /// <summary>
    ///     Makes the bound sections match the list: binds the entries of new mounts, removes those of mounts that left
    ///     the list. Expected outcome: how many mounts have a section.
    /// </summary>
    internal static int Sync()
    {
        ModLog.Verbose($"MountOverrides.Sync(): {Bound.Count} bound, list '{ModSettings.AdjustedMounts.Value}'");
        List<string> wanted = MountOverrideKeys.ParseList(ModSettings.AdjustedMounts.Value);
        foreach (string name in wanted)
        {
            if (!Bound.ContainsKey(name))
            {
                Bound[name] = BindSection(name);
            }
        }

        var gone = new List<string>();
        foreach (string name in Bound.Keys)
        {
            if (!wanted.Exists(w => string.Equals(w, name, StringComparison.OrdinalIgnoreCase)))
            {
                gone.Add(name);
            }
        }

        foreach (string name in gone)
        {
            UnbindSection(name, Bound[name]);
            Bound.Remove(name);
        }

        int count = Bound.Count;
        ModLog.Verbose($"MountOverrides.Sync: returns {count} mount(s) with a section ({gone.Count} removed)");
        return count;
    }

    /// <summary>
    ///     May this part of the mod act on this mount? True for a mount that is not listed. With no mount listed it
    ///     costs one count check (the patches run every frame).
    /// </summary>
    internal static bool Allows(Character mount, MountFunction function)
    {
        bool allowed = true;
        MountEntries e = null;
        if (Bound.Count > 0 && mount != null && Bound.TryGetValue(MountOverrideKeys.NameOf(mount.name), out e))
        {
            allowed = e.Read().Allows(function);
        }

        if (ModLog.IsDue("MountOverrides.Allows", LogPace.Often))
        {
            ModLog.Verbose(
                $"MountOverrides.Allows({(mount != null ? mount.name : "<none>")}, {function}): returns {allowed} " +
                $"({Bound.Count} mount(s) listed)");
        }

        return allowed;
    }

    /// <summary>The entry order inside a section: the manager shows a higher number higher.</summary>
    private static ConfigDescription Described(string text, int n)
    {
        ModLog.Verbose($"MountOverrides.Described(n={n})");
        return new ConfigDescription(text, null, new ConfigurationManagerAttributes { Order = OrderTop - n });
    }

    private static MountEntries BindSection(string prefab)
    {
        ModLog.Verbose($"MountOverrides.BindSection(prefab={prefab})");
        string section = MountOverrideKeys.SectionOf(prefab);
        const string after = "Only used while Disable All is off. ";
        var e = new MountEntries
        {
            All = _config.Bind(section, MountOverrideKeys.DisableAllKey, true,
                Described("On: WSADMounts leaves " + prefab + " alone, it rides exactly as in the normal game, " +
                          "whatever the boxes below say. Off: the boxes below decide which parts of WSADMounts " +
                          "still work on " + prefab + ".", 0)),
            Controls = _config.Bind(section, MountOverrideKeys.ControlsKey, false,
                Described(after + "On: " + prefab + " is steered as in the normal game (W goes, S stops, no " +
                          "walking backwards) and keeps the game's own acceleration, turning and stopping.", 1)),
            Jump = _config.Bind(section, MountOverrideKeys.JumpKey, false,
                Described(after + "On: Space gets you off " + prefab + " as in the normal game, it does not " +
                          "jump.", 2)),
            Attack = _config.Bind(section, MountOverrideKeys.AttackKey, false,
                Described(after + "On: attacking gets you off " + prefab + " as in the normal game, it does not " +
                          "attack.", 3)),
            Sprint = _config.Bind(section, MountOverrideKeys.SprintKey, false,
                Described(after + "On: " + prefab + " runs and uses saddle stamina as in the normal game, " +
                          "WSADMounts' faster sprint and its Enable Mount Sprint switch do not apply to it.", 4))
        };
        KyConfigText.Register(_config); // the new section's texts join the translation table (1.3.0)
        ModLog.Verbose($"MountOverrides.BindSection: returns the {EntryCount} entries of section '{section}'");
        return e;
    }

    private static void UnbindSection(string prefab, MountEntries e)
    {
        ModLog.Verbose($"MountOverrides.UnbindSection(prefab={prefab})");
        var map = (IDictionary<ConfigDefinition, ConfigEntryBase>)_config;
        int removed = 0;
        foreach (ConfigEntry<bool> entry in new[] { e.All, e.Controls, e.Jump, e.Attack, e.Sprint })
        {
            if (map.Remove(entry.Definition))
            {
                removed++;
            }
        }

        _config.Save();
        ModLog.Verbose($"MountOverrides.UnbindSection: removed {removed} of {EntryCount} entries of '{prefab}'");
    }

    /// <summary>The bound config entries of one listed mount.</summary>
    private sealed class MountEntries
    {
        internal ConfigEntry<bool> All;
        internal ConfigEntry<bool> Attack;
        internal ConfigEntry<bool> Controls;
        internal ConfigEntry<bool> Jump;
        internal ConfigEntry<bool> Sprint;

        internal MountOverride Read()
        {
            var choice = new MountOverride(All.Value, Controls.Value, Jump.Value, Attack.Value, Sprint.Value);
            if (ModLog.IsDue("MountEntries.Read", LogPace.Often))
            {
                ModLog.Verbose($"MountEntries.Read: returns {choice}");
            }

            return choice;
        }
    }
}
