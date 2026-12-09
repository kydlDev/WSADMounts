// SadleResetControllsPatch.cs - resets the saddle controls when the rider leaves or loses control

using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using KydlCore.Common;
using WSADMounts.Features.Riding.Infrastructure;

namespace WSADMounts.Integrations.Harmony;

/// <summary>
///     The game resets a saddle's controls when the rider leaves or loses control (Sadle.ResetControlls, private,
///     Valheim 1.0.21): the back step ends too.
/// </summary>
[HarmonyPatch(typeof(Sadle), "ResetControlls")]
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the Prefix / Postfix of a patch class by reflection")]
internal static class SadleResetControllsPatch
{
    private static void Postfix(Sadle __instance)
    {
        bool stopped = MountSteering.Reset(__instance);
        ModLog.Verbose($"SadleResetControllsPatch: controls reset, back step stopped {stopped}");
    }
}
