// SadleAwakePatch.cs - a saddled mount loaded on this client

using HarmonyLib;
using KydlCore.Common;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Infrastructure;

namespace WSADMounts.Integrations.Harmony;

/// <summary>
///     A saddled mount loaded on this client: read its back step from the ZDO (late joiners, zone loads).
/// </summary>
[HarmonyPatch(typeof(Sadle), "Awake")]
internal static class SadleAwakePatch
{
    internal static void Postfix(Character ___m_character, ZNetView ___m_nview)
    {
        MountActions.Register(___m_nview, ___m_character);
        BackwardWalkSync.Register();
        JumpSync.Register();
        BackwardWalkSync.ApplyFromZdo(___m_character);
        if (RuleLog.IsOn())
        {
            ModLog.Every("SadleAwakePatch", LogPace.Rare,
                $"SadleAwakePatch: saddle of {(___m_character != null ? ___m_character.m_name : "<none>")} loaded");
        }
    }
}
