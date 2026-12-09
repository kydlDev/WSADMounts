// MountActions.cs - makes a ridden mount jump or attack

using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using WSADMounts.Configuration;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Domain;

namespace WSADMounts.Features.Riding.Infrastructure;

/// <summary>
///     Makes a ridden mount jump or attack (D-037). The rider owns the mount while riding (Sadle.RPC_RequestControl
///     hands the ZDO to the rider), so the action normally runs right here; otherwise the mod's RPC <see cref="Rpc" />
///     asks the owner. Jump = the game's own Character.Jump (m_jumpForce 10 on Lox / Asksvin / Moose, animator trigger
///     "jump", synced by ZSyncAnimation). Attack = equip one of the mount's own attack items and start it with
///     Humanoid.StartAttack, as MonsterAI.DoAttack does; the AI only swaps the weapon while it has a target and is not
///     attacking (MonsterAI.SelectBestAttack), and a ridden mount that moves never reaches that code
///     (Sadle.UpdateRiding returns true first).
/// </summary>
internal static class MountActions
{
    /// <summary>The jump push counts as lifted when the mount rose more than this (metres).</summary>
    private const float LiftedMetres = 0.5f;

    /// <summary>At most this many mounts are remembered at once.</summary>
    private const int MaxTracked = 16;

    internal const string Rpc = "WSADMounts_MountAction_v1";

    // grace time after the last ground contact in which a push still counts (lab a4auto1: the Moose bounced a few cm
    // off the ledge at the push moment and the jump was skipped - for a player that is a pressed jump that does
    // nothing)
    private const float GroundGrace = 0.25f;

    // The heavy attack each mount fired last (secondary attack cycles through them).
    private static readonly Dictionary<Character, int> LastHeavy = new();

    private static string _lastItem = "-";

    private static readonly AccessTools.FieldRef<Character, float> LastGroundTouch =
        AccessTools.FieldRefAccess<Character, float>("m_lastGroundTouch");

    // mounts whose push is still to come (one jump at a time)
    private static readonly HashSet<Character> Pushing = new();

    /// <summary>
    ///     The last action this client ran as the mount's owner, e.g. "LightAttack started lox_bite" (log and lab
    ///     hooks).
    /// </summary>
    internal static string LastAction { get; private set; } = "none";

    /// <summary>Clears <see cref="LastAction" /> (lab hooks read each action once).</summary>
    internal static void ForgetLast(string why)
    {
        ModLog.Verbose($"MountActions.ForgetLast: '{LastAction}' forgotten ({why})");
        LastAction = "none";
    }

    /// <summary>
    ///     Registers the owner-side RPC on this mount's network view (Sadle.Awake). Expected outcome: true when
    ///     registered.
    /// </summary>
    internal static bool Register(ZNetView view, Character mount)
    {
        bool ok = view != null && view.IsValid() && mount != null;
        if (ok)
        {
            view.Register<int>(Rpc, (sender, kind) => OnRpc(mount, sender, kind));
        }

        if (ModLog.IsDue("MountActions.Register", LogPace.Rare))
        {
            ModLog.Verbose(
                $"MountActions.Register: {(mount != null ? mount.m_name : "<none>")} view " +
                $"valid {view != null && view.IsValid()} -> {ok}");
        }

        {
            bool returnedAt74 = ok;
            if (RuleLog.IsOn())
            {
                ModLog.Every("MountActions.Register:74", LogPace.Often,
                    $"MountActions.Register: returns {returnedAt74} (line 74)");
            }

            return returnedAt74;
        }
    }

    /// <summary>
    ///     The rider asked for <paramref name="kind" />. Expected outcome: true when it ran here (owner) or the RPC to
    ///     the owner was sent.
    /// </summary>
    internal static bool Request(Character mount, ZNetView view, MountActionKind kind)
    {
        if (kind == MountActionKind.None || mount == null || view == null || !view.IsValid())
        {
            ModLog.Verbose(
                $"MountActions.Request: nothing to do (kind {kind}, mount {mount != null}, view " +
                $"valid {view != null && view.IsValid()})");
            {
                bool returnedAt88 = kind == MountActionKind.None;
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"MountActions.Request: returns {returnedAt88} (line 88)");
                }

                return returnedAt88;
            }
        }

        if (view.IsOwner())
        {
            ModLog.Verbose($"MountActions.Request: {mount.m_name} {kind} runs here (this client owns the mount)");
            return Perform(mount, kind, "rider owns the mount");
        }

        view.InvokeRPC(Rpc, (int)kind);
        ModLog.Decision($"mount action of {mount.m_name}", $"sent {kind} to the owner",
            $"owner {view.GetZDO().GetOwner()}, me {ZDOMan.GetSessionID()}");
        {
            bool returnedAt100 = view.IsValid();
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"MountActions.Request: returns {returnedAt100} (line 100)");
            }

            return returnedAt100;
        }
    }

    private static void OnRpc(Character mount, long sender, int kind)
    {
        ZNetView view = mount != null ? mount.GetComponent<ZNetView>() : null;
        bool owner = view != null && view.IsValid() && view.IsOwner();
        bool known = Enum.IsDefined(typeof(MountActionKind), kind);
        if (owner && known)
        {
            Perform(mount, (MountActionKind)kind, $"RPC from {sender}");
        }
        else
        {
            ModLog.Warn(
                $"MountActions.OnRpc: ignored kind {kind} from {sender} (known {known}, owner here {owner}, " +
                $"mount {(mount != null ? mount.m_name : "<none>")})");
        }
    }

    private static bool Perform(Character mount, MountActionKind kind, string why)
    {
        _lastItem = "-";
        bool done = kind == MountActionKind.Jump ? DoJump(mount) : DoAttack(mount, kind);
        LastAction = $"{kind} {(done ? "started" : "not started")} {_lastItem}";
        ModLog.Decision($"mount action of {mount.m_name}", $"{kind} {(done ? "started" : "not started")}", why);
        return done;
    }

    /// <summary>
    ///     Space: the jump starts now (front legs first), the push of the hind legs lifts the mount after
    ///     RideJumpPushDelay (user 2026-11-25, D-039). Expected outcome: true when the mount stood on the ground and
    ///     the push is on its way (one jump at a time).
    /// </summary>
    private static bool DoJump(Character mount)
    {
        bool onGround = mount.IsOnGround() || LastGroundTouch(mount) < GroundGrace;
        bool free = !Pushing.Contains(mount);
        bool start = onGround && free;
        if (start)
        {
            JumpSync.Broadcast(mount); // every client plays the jump clip from the key press on (D-040)
            Pushing.Add(mount);
            mount.StartCoroutine(PushAfter(mount, ModSettings.RideJumpPushDelay.Value));
        }

        ModLog.Verbose(
            $"MountActions.DoJump: {mount.m_name} on ground {onGround}, no jump under way {free} -> push " +
            $"in {ModSettings.RideJumpPushDelay.Value:0.##} s {start}");
        {
            bool returnedAt149 = start;
            if (RuleLog.IsOn())
            {
                ModLog.Every("MountActions.DoJump:149", LogPace.Often,
                    $"MountActions.DoJump: returns {returnedAt149} (line 149)");
            }

            return returnedAt149;
        }
    }

    private static IEnumerator PushAfter(Character mount, float delay)
    {
        ModLog.Verbose($"MountActions.PushAfter: {mount.m_name} front legs lift, hind-leg push in {delay:0.##} s");
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        Pushed(mount);
    }

    /// <summary>
    ///     The hind-leg push: same height every jump (D-039) - the upward speed a slope or a step gave the mount is
    ///     taken away first.
    /// </summary>
    private static void Pushed(Character mount)
    {
        Pushing.Remove(mount);
        Rigidbody body = mount != null ? mount.GetComponent<Rigidbody>() : null;
        float sinceGround = mount != null ? LastGroundTouch(mount) : 99f;
        bool grounded = mount != null && mount.IsOnGround();
        if (body == null || (!grounded && sinceGround >= GroundGrace))
        {
            ModLog.Verbose(
                $"MountActions.Pushed: {(mount != null ? mount.m_name : "<none>")} no push (body {body != null}, on " +
                $"ground {grounded}, {sinceGround:0.00} s since the ground)");
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("MountActions.Pushed:178", LogPace.Often,
                        $"MountActions.Pushed: returns (line 178) - inputs (mount={mount})");
                }

                return;
            }
        }

        Vector3 v = body.linearVelocity;
        float rising = v.y;
        if (grounded)
        {
            if (v.y > 0f)
            {
                v.y = 0f;
                body.linearVelocity = v;
            }

            mount.Jump();
        }
        else
        {
            mount.ForceJump(new Vector3(v.x, mount.m_jumpForce,
                v.z)); // left the ground a moment ago (a bump): the same push
        }

        float after = mount.GetVelocity().y;
        ModLog.Decision($"jump push of {mount.m_name}", after > LiftedMetres ? "lifted" : "did not lift",
            $"on ground {grounded} ({sinceGround:0.00} s since), upward speed before {rising:0.##} m/s (reset to 0), " +
            $"after {after:0.##} m/s, jump force {mount.m_jumpForce:0.#} m/s");
    }

    private static bool DoAttack(Character mount, MountActionKind kind)
    {
        var humanoid = mount as Humanoid;
        List<ItemDrop.ItemData> attacks = AttacksOf(humanoid);
        bool heavy = kind == MountActionKind.HeavyAttack;
        int index;
        if (heavy)
        {
            LastHeavy.TryGetValue(mount, out int last);
            index = MountActionRules.NextHeavy(attacks.Count, last);
        }
        else if (kind == MountActionKind.SecondaryAttack || kind == MountActionKind.TertiaryAttack)
        {
            index = MountActionRules.OwnKeyIndex(kind, attacks.Count); // own keys: a fixed attack per key
        }
        else
        {
            index = attacks.Count > 0 ? MountActionRules.LightIndex : -1;
        }

        if (humanoid == null || index < 0)
        {
            ModLog.Warn(
                $"MountActions.DoAttack: {mount.m_name} has no attack (humanoid {humanoid != null}, " +
                $"attacks {attacks.Count})");
            {
                bool returnedAt230 = index >= 0 && humanoid != null;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("MountActions.DoAttack:230", LogPace.Often,
                        $"MountActions.DoAttack: returns {returnedAt230} (line 230)");
                }

                return returnedAt230;
            }
        }

        ItemDrop.ItemData item = attacks[index];
        _lastItem = Name(item);
        bool equipped = humanoid.IsItemEquiped(item) || humanoid.EquipItem(item, false);
        bool started = equipped && humanoid.StartAttack(null, false);
        if (started && heavy)
        {
            Prune();
            LastHeavy[mount] = index;
        }

        string animation = item.m_shared.m_attack?.m_attackAnimation ?? "<none>";
        ModLog.Verbose(
            $"MountActions.DoAttack: {mount.m_name} {kind} attack {index + 1} of {attacks.Count} '{Name(item)}' " +
            $"(animation {animation}), equipped {equipped}, in attack {humanoid.InAttack()} -> started {started}");
        {
            bool returnedAt247 = started;
            if (RuleLog.IsOn())
            {
                ModLog.Every("MountActions.DoAttack:247", LogPace.Often,
                    $"MountActions.DoAttack: returns {returnedAt247} (line 247)");
            }

            return returnedAt247;
        }
    }

    /// <summary>
    ///     The mount's attack items in the order of its prefab's m_defaultItems (the first one is the light attack).
    /// </summary>
    private static List<ItemDrop.ItemData> AttacksOf(Humanoid humanoid)
    {
        var result = new List<ItemDrop.ItemData>();
        if (humanoid == null || humanoid.m_defaultItems == null)
        {
            ModLog.Verbose(
                $"MountActions.AttacksOf: no attacks (humanoid {humanoid != null}, default " +
                $"items {humanoid?.m_defaultItems != null})");
            {
                List<ItemDrop.ItemData> returnedAt261 = result;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("MountActions.AttacksOf:261", LogPace.Often,
                        $"MountActions.AttacksOf: returns {returnedAt261} (line 261)");
                }

                return returnedAt261;
            }
        }

        List<ItemDrop.ItemData> carried = humanoid.GetInventory().GetAllItems();
        foreach (GameObject prefab in humanoid.m_defaultItems)
        {
            // by prefab first: several attacks of one mount share the display name (Moose: all three; Asksvin: Bite and
            // Pounce, lab a4act1)
            ItemDrop drop = prefab != null ? prefab.GetComponent<ItemDrop>() : null;
            string name = drop != null ? drop.m_itemData.m_shared.m_name : null;
            ItemDrop.ItemData item =
                carried.Find(i => i.m_dropPrefab == prefab && !result.Contains(i) && i.HavePrimaryAttack())
                ?? carried.Find(i =>
                    name != null && i.m_shared.m_name == name && i.m_dropPrefab == null && !result.Contains(i) &&
                    i.HavePrimaryAttack());
            if (item != null)
            {
                result.Add(item);
            }
        }

        ModLog.Verbose(
            $"MountActions.AttacksOf: {humanoid.m_name} {result.Count} attack(s) of {humanoid.m_defaultItems.Length} " +
            $"default item(s), {carried.Count} carried: {string.Join(", ", result.ConvertAll(Name).ToArray())}");
        {
            List<ItemDrop.ItemData> returnedAt285 = result;
            if (RuleLog.IsOn())
            {
                ModLog.Every("MountActions.AttacksOf:285", LogPace.Often,
                    $"MountActions.AttacksOf: returns {returnedAt285} (line 285)");
            }

            return returnedAt285;
        }
    }

    private static string Name(ItemDrop.ItemData item)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("MountActions.Name", LogPace.Often, $"MountActions.Name(item={item})");
        }

        {
            string returnedAt291 = item.m_dropPrefab != null ? item.m_dropPrefab.name : item.m_shared.m_name;
            if (RuleLog.IsOn())
            {
                ModLog.Every("MountActions.Name:291", LogPace.Often,
                    $"MountActions.Name: returns {returnedAt291} (line 291)");
            }

            return returnedAt291;
        }
    }

    private static void Prune()
    {
        if (LastHeavy.Count < MaxTracked)
        {
            ModLog.Verbose($"MountActions.Prune: {LastHeavy.Count} mount(s) known, nothing to forget yet");
            return;
        }

        var gone = new List<Character>();
        foreach (Character known in LastHeavy.Keys)
        {
            if (known == null)
            {
                gone.Add(known);
            }
        }

        gone.ForEach(g => LastHeavy.Remove(g));
        ModLog.Verbose($"MountActions.Prune: {gone.Count} unloaded mount(s) forgotten, {LastHeavy.Count} left");
    }
}
