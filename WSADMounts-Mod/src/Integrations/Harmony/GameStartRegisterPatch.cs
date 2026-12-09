// GameStartRegisterPatch.cs - registers the back-step RPC for every new network session

using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using KydlCore.Common;
using WSADMounts.Features.Riding.Infrastructure;

namespace WSADMounts.Integrations.Harmony;

/// <summary>
///     D-031: registers the back-step RPC for every new network session (Game.Start runs when a world is entered;
///     ZRoutedRpc exists by then), and lets a mount that loads on this client start its reversed walk from its ZDO
///     (Sadle.Awake). Valheim 1.0.30.
/// </summary>
[HarmonyPatch(typeof(Game), "Start")]
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the Prefix / Postfix of a patch class by reflection")]
internal static class GameStartRegisterPatch
{
    private static void Postfix()
    {
        bool registered = BackwardWalkSync.Register();
        string state = registered ? "registered" : "NOT registered (ZRoutedRpc is not ready)";
        string others = registered
            ? "are told when a mount steps back"
            : "cannot be told about back steps until it is";
        ModLog.Verbose($"GameStartRegisterPatch: back-step RPC {state} - other clients {others}");
    }
}
