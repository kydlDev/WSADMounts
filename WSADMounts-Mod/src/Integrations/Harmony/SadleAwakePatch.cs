// SadleAwakePatch.cs - a saddled mount loaded on this client

using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using KydlCore.Common;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Infrastructure;

namespace WSADMounts.Integrations.Harmony;

/// <summary>
///     A saddled mount loaded on this client: read its back step from the ZDO (late joiners, zone loads).
/// </summary>
[HarmonyPatch(typeof(Sadle), "Awake")]
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the Prefix / Postfix of a patch class by reflection")]
internal static class SadleAwakePatch
{
    private static void Postfix(Character ___m_character, ZNetView ___m_nview)
    {
        MountActions.Register(___m_nview, ___m_character);
        BackwardWalkSync.Register();
        JumpSync.Register();
        BackwardWalkSync.ApplyFromZdo(___m_character);
        ModLog.Every("SadleAwakePatch", LogPace.Rare,
            $"SadleAwakePatch: saddle of {(___m_character != null ? ___m_character.m_name : "<none>")} loaded");
    }
}
