// Plugin.cs - the BepInEx entry point of the mod: binds the config, installs the patches, loads the bundle

using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Integrations.Harmony;
using UnityEngine;
using WSADMounts.Bootstrap;
using WSADMounts.Configuration;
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
public sealed class Plugin : BaseUnityPlugin
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    internal const string ModGuid = "com.kydldev.WSADMounts";
    internal const string ModName = "WSADMounts";
    internal const string ModVersion = "1.0.6";
    internal const string BundleName = "wsadmounts";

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
        Loc.Register(UiText.En); // Ui. = WSADMounts.Ui (the Unity project's views and texts, linked into the mod)

        Bundle = KyBundles.Load(BundleName);
        // Harmony patches live in src/Integrations/Harmony (MIGRATION_PLAN A5); each one asks the FeatureRegistry
        // whether its feature runs
        KyPatches.ApplyAll(new Harmony(ModGuid), "parts of the mod do not work");
        _installer = new ModInstaller(Config);
        bool installed =
            _installer.Install(); // features + the mod's KY hub page (F6), started per their Enable switches
        ModLog.Verbose("Plugin: Awake finished, installer " + (installed ? "ok" : "had failures"));
    }

    private void OnDestroy()
    {
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        ModLog.Verbose($"Plugin: destroyed, installer gone={_installer == null}");
    }
}
