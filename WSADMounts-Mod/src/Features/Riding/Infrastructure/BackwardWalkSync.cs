// BackwardWalkSync.cs - tells every client when a mount starts or stops stepping back, and with which style

using System.Diagnostics.CodeAnalysis;
using KydlCore.Common;
using UnityEngine;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Domain;

namespace WSADMounts.Features.Riding.Infrastructure;

/// <summary>
///     Tells every client when a mount starts or stops stepping back, and with which style (D-012, D-031): the mount's
///     owner (the rider) sends one routed RPC to everybody on each change; each client starts / stops
///     <see cref="BackwardWalkPlayer" /> on its own copy of the mount. Players who arrive later read the same facts
///     from the mount's ZDO when it loads (<see cref="ApplyFromZdo" />).
/// </summary>
[SuppressMessage("Major Code Smell", "S4055:String literals should not be duplicated or localized",
    Justification = "The mod has English texts only (user rule: no other languages), so there are no resource files")]
internal static class BackwardWalkSync
{
    internal const string Rpc = "WSADMounts_BackStep_v1";

    private static ZRoutedRpc _registered;

    /// <summary>
    ///     Registers the RPC once per network session (ZRoutedRpc is made new for every world). Expected outcome: true
    ///     when registered.
    /// </summary>
    internal static bool Register()
    {
        ZRoutedRpc rpc = ZRoutedRpc.instance;
        if (rpc != null && !ReferenceEquals(rpc, _registered))
        {
            rpc.Register<ZDOID, bool, int>(Rpc, OnBackStep);
            _registered = rpc;
            ModLog.Verbose($"BackwardWalkSync: RPC {Rpc} registered");
        }

        bool done = rpc != null && ReferenceEquals(rpc, _registered);
        ModLog.Verbose($"BackwardWalkSync.Register: {(rpc == null ? "no ZRoutedRpc yet" : "ok")} -> {done}");
        return done;
    }

    /// <summary>The owner's back step changed: tell everybody (this client included).</summary>
    internal static void Broadcast(Character mount, bool back, BackwardAnimation style)
    {
        ZNetView view = mount != null ? mount.GetComponent<ZNetView>() : null;
        if (ZRoutedRpc.instance != null && view != null && view.IsValid())
        {
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, Rpc, view.GetZDO().m_uid, back, (int)style);
            ModLog.Verbose($"BackwardWalkSync.Broadcast: {mount.m_name} back {back} style {style}");
        }
        else
        {
            ModLog.Verbose(
                $"BackwardWalkSync.Broadcast: not sent (rpc {ZRoutedRpc.instance != null}, view " +
                $"valid {view != null && view.IsValid()})");
        }
    }

    /// <summary>
    ///     A mount loaded on this client (Sadle.Awake): start the reversed walk if its ZDO says it is stepping back.
    /// </summary>
    internal static void ApplyFromZdo(Character mount)
    {
        ZNetView view = mount != null ? mount.GetComponent<ZNetView>() : null;
        ZDO zdo = view != null && view.IsValid() ? view.GetZDO() : null;
        bool back = zdo != null && zdo.GetBool(MountSteering.ZdoBack);
        if (back)
        {
            Apply(mount.gameObject, true, (BackwardAnimation)zdo.GetInt(MountSteering.ZdoStyle), "ZDO on load");
        }
        else
        {
            ModLog.Every("BackwardWalkSync.ApplyFromZdo", LogPace.Rare,
                $"BackwardWalkSync: {(mount != null ? mount.m_name : "<none>")} loaded here, its ZDO " +
                $"says {MountSteering.ZdoBack} = false (ZDO {(zdo != null ? "read" : "not available")}), so it " +
                $"is not shown stepping back");
        }
    }

    private static void OnBackStep(long sender, ZDOID id, bool back, int style)
    {
        GameObject go = ZNetScene.instance != null ? ZNetScene.instance.FindInstance(id) : null;
        if (go != null)
        {
            Apply(go, back, (BackwardAnimation)style, $"RPC from {sender}");
        }
        else
        {
            ModLog.Verbose(
                $"BackwardWalkSync.OnBackStep: mount {id} is not loaded here (back {back}) - its ZDO is read when it " +
                $"loads");
        }
    }

    private static void Apply(GameObject go, bool back, BackwardAnimation style, string why)
    {
        bool result = back ? BackwardWalkPlayer.StartOn(go, style) : BackwardWalkPlayer.StopOn(go, "back step ended");
        ModLog.Decision($"back step of {go.name} seen here", back ? $"show style {style}" : "normal",
            $"{why}, applied {result}");
    }
}
