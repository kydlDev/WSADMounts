// ModTestHooks.cs - the TestLab hooks that the suite calls by name

using System;
using KydlCore.Common;
using UnityEngine;
using WSADMounts.Bootstrap;
using WSADMounts.Features.Riding.Domain;
using WSADMounts.Features.Riding.Infrastructure;

namespace WSADMounts.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks (spec 8.7) for the suite in tests/TestLab/suites/WSADMounts. A hook is a static method with
///     [TestHook("name")];
///     DrakesTestLab finds it by the attribute's NAME (the mod has no reference to DrakesTestLab; TestHookAttribute
///     comes from KydlCore.dll: KydlCore.Common.TestHookAttribute). Names start with "WSADMounts." so two mods never
///     clash. Hooks call the REAL code paths, never a copy of a rule. Reads return short values a suite compares with
///     expect / contains / notContains (NOT min / max: a `do: hook` step silently ignores them, PROJECT_RULES 21). A
///     hook that returns false for a reason logs that reason.
/// </summary>
internal static class ModTestHooks
{
    /// <summary>
    ///     Every test starts here: the player on the open arena spot 70 m from the lab start, facing +z, god mode on.
    /// </summary>
    [TestHook("WSADMounts.arena")]
    private static string Arena()
    {
        return TestArena.MovePlayer();
    }

    /// <summary>
    ///     All Startup_* / World_* checks of InGameTests (the ones Kydl.GameProbe runs): "PASS: ..." or "FAIL: ...".
    /// </summary>
    [TestHook("WSADMounts.selftest")]
    private static string SelfTest()
    {
        return TestLabSupport.RunInGameTests(typeof(InGameTests));
    }

    /// <summary>
    ///     May this part of the mod (Controls, Jump, Attack, Sprint) act on the mount the last mountSpawn made? Reads
    ///     the real per-mount choices (MountOverrides). Returns "allows True ..." / "allows False ...".
    /// </summary>
    [TestHook("WSADMounts.mountAllows")]
    private static string MountAllows(string function)
    {
        GameObject spawned = RidingTestHooks.TestMount;
        Character mount = spawned != null ? spawned.GetComponent<Character>() : null;
        bool parsed = Enum.TryParse(function, true, out MountFunction part);
        bool allows = parsed && MountOverrides.Allows(mount, part);
        string result = $"allows {allows} {function} (mounts listed {MountOverrides.Count}, mount " +
                        $"{(mount != null ? mount.name : "none")}, known part {parsed})";
        ModLog.Info($"ModTestHooks.MountAllows: {result}");
        return result;
    }

    /// <summary>Is the feature running (FeatureRegistry state after its Enable switches)?</summary>
    [TestHook("WSADMounts.featureRunning")]
    private static bool FeatureRunning(string id)
    {
        bool running = ModInstaller.Current != null && ModInstaller.Current.Features.IsRunning(id);
        ModLog.Verbose(
            $"ModTestHooks.FeatureRunning: '{id}' running {running} " +
            $"(installer {(ModInstaller.Current != null ? "present" : "missing")})");
        return running;
    }
}
