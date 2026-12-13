// Plugin.cs - the BepInEx entry point of the mod: binds the config, installs the patches, loads the bundle

using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using WSADMounts.Bootstrap;
using WSADMounts.Configuration;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Infrastructure;
using WSADMounts.Ui;

// Plugin.cs - the BepInEx entry point of WSADMounts: logging, config, bundle, Harmony patches and the installer

[assembly: AssemblyVersion(Plugin.ModVersion + ".0")] // one source: ModVersion (Sonar S3904)

namespace WSADMounts.Bootstrap;

/// <summary>
///     WSADMounts: Ride tamed mounts with all movement keys: W/A/S/D (your own key bindings) and walking backwards, on
///     keyboard and controller. Entry point. Order in Awake matters: log first, then the config (player settings), then
///     text, then everything that uses them.
/// </summary>
[BepInPlugin(ModGuid, ModName, ModVersion)]
// HARD dependency on KydlCore (T-070): BepInEx loads KydlCore first and refuses to load this mod without it (or with an
// older one). The version here = the KydlCore version in manifest.json (a test checks it). Raise both together when the
// mod needs a newer KydlCore.
[BepInDependency(KydlCore.Bootstrap.Plugin.ModGuid, "1.2.3")]
// Network check: ModSync.cs (KydlCore 1.2.3 KyNetwork, ClientOnly). Nothing is synced from the server. Reason in
// docs\Dependencies.md.
[SuppressMessage("Major Code Smell", "S3881:\"IDisposable\" should be implemented correctly",
    Justification = "Dispose() carries one log line because every method of the mod logs (project rule)")]
[SuppressMessage("Major Code Smell", "S2339:Public constant members should not be used",
    Justification = "BepInEx reads ModGuid, ModName and ModVersion from attributes, which need compile-time constants")]
public class Plugin : BaseUnityPlugin, IDisposable
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    public const string ModGuid = "com.kydldev.WSADMounts";
    public const string ModName = "WSADMounts";
    public const string ModVersion = "1.0.5";
    public const string BundleName = "wsadmounts";

    private ConfigReloader _cfgWatcher;
    private ModInstaller _installer;

    internal static Plugin Instance { get; private set; }

    /// This mod's AssetBundle (null while the mod has none yet: Unity has not built one).
    internal static AssetBundle Bundle { get; private set; }

    private void Awake()
    {
        Instance = this;
        ModLog.Init(Logger, ModName, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        RuleLog.Sink = ModLog.Verbose; // the pure code logs through ModLog (PROJECT_RULES 8)
        RuleLog.DebugOn = () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value;
        ModLog.Info(ModName + " " + ModVersion + " loaded (dll built " +
                    File.GetLastWriteTime(typeof(Plugin).Assembly.Location).ToString("yyyy-MM-dd HH:mm:ss") +
                    ")");

        // the UI kit, its log, the input lock and the F6 hub belong to KydlCore: this mod sets no log sink / owner /
        // lock and has no menu key
        ModSync.Start(); // the version check against a server that has the mod too (KydlCore KyNetwork, ClientOnly)
        ModSettings.Bind(Config);
        _cfgWatcher = new ConfigReloader(Config);
        Loc.Register(UiText.En); // Ui. = WSADMounts.Ui (the Unity project's views and texts, linked into the mod)

        Bundle = LoadBundle();
        // Harmony patches live in src/Integrations/Harmony (MIGRATION_PLAN A5); each one asks the FeatureRegistry
        // whether its feature runs
        new Harmony(ModGuid).PatchAll(typeof(Plugin).Assembly);
        _installer = new ModInstaller(Config);
        bool installed =
            _installer.Install(); // features + the mod's KY hub page (F6), started per their Enable switches
        Config.SettingChanged +=
            OnSettingChanged; // a player's config change switches features at once (PROJECT_RULES 17)
        ModLog.Verbose("Plugin: Awake finished (architecture " + Architecture.Tag +
                       ", Harmony patches applied, installer " + (installed ? "ok" : "had failures") + ")");
    }

    private void Update()
    {
        if (RuleLog.IsOn())
        {
            string watcher = _cfgWatcher != null
                ? "polling the config file for edits"
                : "absent, so edits to the config file on disk are not picked up";
            ModLog.Every("Plugin.Update", LogPace.Often, $"Plugin.Update: config watcher {watcher}");
        }

        if (_cfgWatcher != null)
        {
            _cfgWatcher.Tick();
        }

        TertiaryKey.Poll(); // remembers a Tertiary Attack Key press until the next control frame
    }

    private void OnDestroy()
    {
        bool hadInstaller = _installer != null, hadWatcher = _cfgWatcher != null;
        Config.SettingChanged -= OnSettingChanged;
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        Dispose();

        ModLog.Verbose(
            $"Plugin: destroyed - config listener removed, " +
            $"installer {(hadInstaller ? "uninstalled" : "was never created")}, config " +
            $"watcher {(hadWatcher ? "disposed" : "was never created")}");
    }

    /// <summary>Releases what the plugin owns: the config file watcher.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
        string watcher = _cfgWatcher == null ? "gone" : "still set";
        ModLog.Verbose($"Plugin.Dispose: done, finalizer suppressed (config watcher {watcher})");
    }

    /// <summary>The dispose pattern: only the managed config watcher is owned here.</summary>
    protected virtual void Dispose(bool disposing)
    {
        bool had = disposing && _cfgWatcher != null;
        if (had)
        {
            _cfgWatcher.Dispose();
            _cfgWatcher = null;
        }

        ModLog.Verbose(
            $"Plugin.Dispose(disposing={disposing}): config watcher {(had ? "disposed" : "left as it was")}");
    }

    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        ModLog.Verbose("Plugin: config [" + e.ChangedSetting.Definition.Section + "] " +
                       e.ChangedSetting.Definition.Key + " changed - refreshing the features");
        if (_installer != null)
        {
            _installer.Refresh();
        }
    }

    // 1) embedded in the DLL (Kydl.Mod.targets embeds Assets\<bundle>; read fully into memory: LoadFromStream breaks
    // once the stream
    //    is disposed), 2) the file next to the DLL (the Gale test profile gets both). No bundle at all is normal for a
    //    new mod.
    private static AssetBundle LoadBundle()
    {
        Assembly asm = typeof(Plugin).Assembly;
        AssetBundle result = LoadEmbeddedBundle(asm) ?? LoadBundleFile(asm);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Plugin.LoadBundle: returns {result}");
        }

        return result;
    }

    /// <summary>The bundle embedded in the DLL, or null when there is none or it cannot be loaded.</summary>
    private static AssetBundle LoadEmbeddedBundle(Assembly asm)
    {
        AssetBundle found = null;
        foreach (string res in asm.GetManifestResourceNames())
        {
            if (found == null && (res == BundleName || res.EndsWith("." + BundleName)))
            {
                found = ReadEmbeddedBundle(asm, res);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Plugin.LoadEmbeddedBundle: returns {found}");
        }

        return found;
    }

    /// <summary>Reads one embedded resource fully into memory and loads it as a bundle (null when it fails).</summary>
    private static AssetBundle ReadEmbeddedBundle(Assembly asm, string res)
    {
        AssetBundle bundle;
        using (Stream stream = asm.GetManifestResourceStream(res))
        {
            using (var ms = new MemoryStream())
            {
                if (stream != null)
                {
                    stream.CopyTo(ms);
                }

                bundle = AssetBundle.LoadFromMemory(ms.ToArray());
            }
        }

        if (bundle != null)
        {
            ModLog.Verbose("Plugin: bundle '" + BundleName + "' loaded from the DLL (" +
                           bundle.GetAllAssetNames().Length + " asset(s))");
        }
        else
        {
            ModLog.Warn("Plugin: the embedded bundle '" + res + "' could not be loaded");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Plugin.ReadEmbeddedBundle: {res} returns {bundle}");
        }

        return bundle;
    }

    /// <summary>The bundle file next to the DLL, or null when there is none or it cannot be loaded.</summary>
    private static AssetBundle LoadBundleFile(Assembly asm)
    {
        string path = Path.Combine(Path.GetDirectoryName(asm.Location) ?? "", BundleName);
        AssetBundle bundle = null;
        if (File.Exists(path))
        {
            bundle = AssetBundle.LoadFromFile(path);
            if (bundle == null)
            {
                ModLog.Warn("Plugin: bundle file " + path + " could not be loaded");
            }
            else
            {
                ModLog.Verbose("Plugin: bundle loaded from " + path);
            }
        }
        else
        {
            ModLog.Verbose("Plugin: no bundle '" + BundleName + "' (not embedded, not at " + path +
                           ") - fine until the mod has assets");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Plugin.LoadBundleFile: {path} returns {bundle}");
        }

        return bundle;
    }
}
