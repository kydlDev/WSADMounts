// Plugin.cs - the BepInEx entry point of the mod: binds the config, installs the patches, loads the bundle

using System;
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
[BepInDependency("com.kydldev.KydlCore", "1.3.0")]
// Network check: ModSync.cs (KydlCore 1.2.4 KyNetwork, ClientOnly). Nothing is synced from the server. Reason in
// docs\Dependencies.md.
public sealed class Plugin : BaseUnityPlugin, IDisposable
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    internal const string ModGuid = "com.kydldev.WSADMounts";
    internal const string ModName = "WSADMounts";
    internal const string ModVersion = "1.0.6";
    internal const string BundleName = "wsadmounts";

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
        TertiaryKey.Register(); // the key remembers a press until the next control frame (KyKey.Remembered)
        // 1.3.0: section names, setting names, descriptions and drop-down values go into the translation table, so the
        // F6 page shows them in the player's language (the .cfg file stays English)
        KyConfigText.Register(Config);
        _cfgWatcher = new ConfigReloader(Config);
        Loc.Register(UiText.En); // Ui. = WSADMounts.Ui (the Unity project's views and texts, linked into the mod)

        Bundle = KyBundles.Load(BundleName);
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
            $"Plugin: destroyed - config listener removed, installer " +
            $"{(hadInstaller ? "uninstalled" : "was never created")}, config watcher " +
            $"{(hadWatcher ? "disposed" : "was never created")}");
    }

    /// <summary>Releases what the plugin owns: the config file watcher.</summary>
    public void Dispose()
    {
        bool had = _cfgWatcher != null;
        _cfgWatcher?.Dispose();
        _cfgWatcher = null;
        ModLog.Verbose($"Plugin.Dispose: config watcher {(had ? "disposed" : "was not set")}");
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
}
