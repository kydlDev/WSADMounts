// BoulderTestHooks.cs - testLab hooks for jumping a ridden mount onto a boulder

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using KydlCore.Common;
using UnityEngine;
using WSADMounts.Core;

namespace WSADMounts.Testing.TestHooks;

/// <summary>
///     TestLab hooks for jumping a ridden mount onto a boulder (user 2026-11-25 17:47: "add a big boulder in front of
///     the mounts and they jump on top of it, or at least somewhat to the side ... screenshots from the side to see how
///     the animation looks"). One of the game's rocks, scaled to a flat boulder, stands in the mount's path;
///     <see cref="BoulderWatch" /> remembers whether the mount stood on its top. TEST ONLY.
/// </summary>
[SuppressMessage("Major Code Smell", "S4055:String literals should not be duplicated or localized",
    Justification = "The mod has English texts only (user rule: no other languages), so there are no resource files")]
internal static class BoulderTestHooks
{
    /// <summary>A rock mesh thinner than this (metres) is scaled as if it were this thick.</summary>
    private const float MinExtent = 0.1f;

    /// <summary>The rock's visible base stands this far above the ground (5 cm).</summary>
    private const float BaseLift = 0.05f;

    /// <summary>The boulder top may differ this much from the asked height (metres).</summary>
    private const float TopTolerance = 0.3f;

    /// <summary>Two sizes are close when they differ by at most this fraction of the larger one.</summary>
    private const float CloseFraction = 0.3f;

    /// <summary>A flat vector shorter than this has no direction.</summary>
    private const float MinFlatLength = 1e-6f;

    // lab a4bld1: rock4_forest's collision box (27.8 x 16.8 x 24.2 m) is far bigger than the rock you see, so it
    // floated as a thin slab;
    // a rock is used only when its colliders match its visible mesh (BoulderSpawn checks it)
    private static readonly string[] Rocks =
    {
        "rock1_mountain", "rock2_mountain", "rock3_mountain", "rock4_coast", "rock2_heath", "rock3_ice", "rock4_forest",
        "Rock_3", "Rock_4"
    };

    private static readonly List<GameObject> Placed = new();
    private static readonly List<Bounds> PlacedBounds = new();
    private static GameObject _rock;
    private static Vector3 _forward = Vector3.forward;

    /// <summary>
    ///     A boulder `ahead` metres in front of the test mount's front, its centre `side` metres to the right, `height`
    ///     x `size` x `size` metres. With `behind` true it stands right behind the last boulder instead (a step: user
    ///     2026-11-25, D-039 "in 2 jumps to get on top"); boulder numbers count from 1 in spawn order. Returns "boulder
    ///     1 rock1_mountain top 1.30 m, 6.0 x 6.0 m, ...".
    /// </summary>
    [TestHook("WSADMounts.boulderSpawn")]
    private static string BoulderSpawn(double ahead = 12d, double side = 0d, double height = 1.3d, double size = 6d,
        bool behind = false)
    {
        Character mount = RidingTestHooks.TestMount != null
            ? RidingTestHooks.TestMount.GetComponent<Character>()
            : null;
        if (mount == null)
        {
            ModLog.Warn("BoulderTestHooks.BoulderSpawn: no test mount");
            return "no mount";
        }

        if (!behind || PlacedBounds.Count == 0)
        {
            Remove("new boulder");
            _forward = Flat(mount.transform.forward);
        }

        Vector3 forward = _forward;
        var right = Vector3.Cross(Vector3.up, forward);
        float half = (float)size / 2f;
        Vector3 centre = behind && PlacedBounds.Count > 0
            ? Behind(PlacedBounds[PlacedBounds.Count - 1], forward, half)
            : mount.transform.position + forward * (mount.GetRadius() + (float)ahead + half) + right * (float)side;
        float ground = GroundAt(centre);

        string name = PickRock(centre, forward);
        if (_rock == null)
        {
            ModLog.Warn($"BoulderTestHooks.BoulderSpawn: no rock whose colliders match its mesh among {Rocks.Length}");
            return "no fitting rock";
        }

        Bounds rockBounds = FitRock(size, height, ground, out Vector3 rawSize);
        Placed.Add(_rock);
        PlacedBounds.Add(rockBounds);
        ModLog.Check("BoulderTestHooks: boulder collider top above the ground", rockBounds.max.y - ground,
            (float)height, TopTolerance, "m");

        BoulderWatch watch = mount.GetComponent<BoulderWatch>() ?? mount.gameObject.AddComponent<BoulderWatch>();
        watch.Begin(PlacedBounds);
        float nearEdge = Vector3.Dot(rockBounds.center - mount.transform.position, forward) - rockBounds.size.z / 2f;
        string answer =
            $"boulder {PlacedBounds.Count} {name} top {rockBounds.max.y - ground:0.00} m, " +
            $"{rockBounds.size.x:0.0} x {rockBounds.size.z:0.0} m, near edge {nearEdge:0.0} m ahead of the mount, " +
            $"side {side:0.0} m, behind the last {behind}";
        ModLog.Info($"BoulderTestHooks.BoulderSpawn: {answer} (raw size {rawSize}, ground {ground:0.00})");
        return answer;
    }

    /// <summary>The ground height under a point (the point's own height when the zone system has none).</summary>
    private static float GroundAt(Vector3 centre)
    {
        float ground = centre.y;
        if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(centre, out float h))
        {
            ground = h;
        }

        ModLog.Verbose($"BoulderTestHooks.GroundAt({centre}) -> {ground:0.00} m");
        return ground;
    }

    /// <summary>
    ///     Scales the picked rock to the wanted size, sets its visible base on the ground; its collider bounds.
    /// </summary>
    private static Bounds FitRock(double size, double height, float ground, out Vector3 rawSize)
    {
        Bounds raw = Visible(_rock);
        rawSize = raw.size;
        Vector3 scale = _rock.transform.localScale;
        scale.x *= (float)size / Mathf.Max(MinExtent, raw.size.x);
        scale.y *= (float)height / Mathf.Max(MinExtent, raw.size.y);
        scale.z *= (float)size / Mathf.Max(MinExtent, raw.size.z);
        _rock.transform.localScale = scale;
        Physics.SyncTransforms();
        Bounds scaled = Visible(_rock);
        _rock.transform.position +=
            new Vector3(0f, ground - scaled.min.y + BaseLift, 0f); // the visible base 5 cm above the ground
        Physics.SyncTransforms();
        Bounds rockBounds = BoundsOf(_rock);
        ModLog.Verbose($"BoulderTestHooks.FitRock: raw size {rawSize} -> collider bounds {rockBounds}");
        return rockBounds;
    }

    /// <summary>
    ///     "jump" once the mount stands on the ground and, at its speed now, would land in the middle of boulder `rock`
    ///     (from
    ///     1) after `air` seconds in the air; "wait" before. The lab polls it with `wait until` and then presses Jump.
    /// </summary>
    [TestHook("WSADMounts.boulderJumpPoint")]
    private static string BoulderJumpPoint(double air = 0.8d, int rock = 1)
    {
        Character mount = RidingTestHooks.TestMount != null
            ? RidingTestHooks.TestMount.GetComponent<Character>()
            : null;
        if (mount == null || rock < 1 || rock > PlacedBounds.Count)
        {
            ModLog.Warn(
                $"BoulderTestHooks.BoulderJumpPoint: mount {mount != null}, boulder {rock} of {PlacedBounds.Count}");
            return "no mount or no boulder";
        }

        Vector3 forward = Flat(mount.transform.forward);
        float toMiddle = Vector3.Dot(PlacedBounds[rock - 1].center - mount.transform.position, forward);
        Vector3 v = mount.GetVelocity();
        float speed = new Vector2(v.x, v.z).magnitude;
        bool grounded = mount.IsOnGround();
        bool now = grounded && toMiddle <= speed * (float)air;
        if (now || ModLog.IsDue("BoulderTestHooks.JumpPoint", LogPace.Quick))
        {
            ModLog.Info(
                $"BoulderTestHooks.BoulderJumpPoint: boulder {rock} middle {toMiddle:0.0} m ahead, speed {speed:0.0} " +
                $"m/s x {air:0.0} s = {speed * air:0.0} m, on ground {grounded} -> {(now ? "jump" : "wait")}");
        }

        return now ? "jump" : "wait";
    }

    /// <summary>
    ///     Whether the mount stood on top of boulder `rock` (from 1: grounded, over it, at its height) since
    ///     boulderSpawn. Returns "ok" or "bad: ...".
    /// </summary>
    [TestHook("WSADMounts.boulderLanded")]
    private static string BoulderLanded(int rock = 1)
    {
        BoulderWatch watch = RidingTestHooks.TestMount != null
            ? RidingTestHooks.TestMount.GetComponent<BoulderWatch>()
            : null;
        string facts = watch != null ? watch.Facts() : "no watch";
        bool landed = watch != null && watch.LandedOn(rock - 1);
        ModLog.Info($"BoulderTestHooks.BoulderLanded: {facts} -> {(landed ? "ok" : "bad")}");
        return landed ? "ok" : $"bad: not on top - {facts}";
    }

    /// <summary>Stops the lab's ride input now (the mount stays where it is). Returns "input stopped".</summary>
    [TestHook("WSADMounts.rideInputStop")]
    private static string RideInputStop()
    {
        RideTestInput.Disarm("rideInputStop hook");
        return "input stopped";
    }

    /// <summary>Removes the boulder. Returns "boulder removed".</summary>
    [TestHook("WSADMounts.boulderRemove")]
    private static string BoulderRemove()
    {
        Remove("boulderRemove hook");
        return "boulder removed";
    }

    internal static void Remove(string why)
    {
        int had = 0;
        foreach (GameObject rock in Placed)
        {
            if (rock == null)
            {
                continue;
            }

            had++;
            ZNetView view = rock.GetComponent<ZNetView>();
            if (view != null && view.IsValid())
            {
                view.Destroy();
            }
            else
            {
                Object.Destroy(rock);
            }
        }

        Placed.Clear();
        PlacedBounds.Clear();
        _rock = null;
        ModLog.Verbose($"BoulderTestHooks.Remove: {why}, removed {had} boulder(s)");
    }

    /// <summary>The centre for a boulder of half depth `half` standing right behind `last` (along `forward`).</summary>
    private static Vector3 Behind(Bounds last, Vector3 forward, float half)
    {
        float lastHalf =
            Mathf.Abs(Vector3.Dot(last.extents, new Vector3(Mathf.Abs(forward.x), 0f, Mathf.Abs(forward.z))));
        Vector3 centre = new Vector3(last.center.x, last.min.y, last.center.z) + forward * (lastHalf + half);
        ModLog.Verbose($"BoulderTestHooks.Behind: last boulder half depth {lastHalf:0.0} m -> centre {centre}");
        return centre;
    }

    /// <summary>
    ///     Instantiates the first rock of <see cref="Rocks" /> whose collider box is within 30 % of its visible mesh
    ///     box. Expected outcome: its prefab name.
    /// </summary>
    private static string PickRock(Vector3 at, Vector3 forward)
    {
        foreach (string rock in Rocks)
        {
            GameObject source = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(rock) : null;
            if (source == null)
            {
                continue;
            }

            _rock = Object.Instantiate(source, at, Quaternion.LookRotation(forward));
            Physics.SyncTransforms();
            Vector3 seen = Visible(_rock).size, solid = BoundsOf(_rock).size;
            bool fits = seen.y > 0.1f && Close(seen.x, solid.x) && Close(seen.y, solid.y) && Close(seen.z, solid.z);
            ModLog.Info(
                $"BoulderTestHooks.PickRock: {rock} visible {seen}, colliders {solid} " +
                $"-> {(fits ? "used" : "skipped")}");
            if (fits)
            {
                return rock;
            }

            Object.Destroy(_rock);
            _rock = null;
        }

        ModLog.Warn("BoulderTestHooks.PickRock: none fits");
        return "<none>";
    }

    private static bool Close(float a, float b)
    {
        return Mathf.Abs(a - b) <= CloseFraction * Mathf.Max(a, b);
    }

    private static Bounds Visible(GameObject go)
    {
        var bounds = new Bounds(go.transform.position, Vector3.zero);
        bool first = true;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer)
            {
                continue;
            }

            if (first)
            {
                bounds = r.bounds;
                first = false;
            }
            else
            {
                bounds.Encapsulate(r.bounds);
            }
        }

        ModLog.Verbose($"BoulderTestHooks.Visible: {go.name} -> {bounds.size} at {bounds.center}");
        return bounds;
    }

    private static Bounds BoundsOf(GameObject go)
    {
        Collider[] colliders = go.GetComponentsInChildren<Collider>();
        var bounds = new Bounds(go.transform.position, Vector3.zero);
        bool first = true;
        foreach (Collider c in colliders)
        {
            if (!c.enabled || c.isTrigger)
            {
                continue;
            }

            if (first)
            {
                bounds = c.bounds;
                first = false;
            }
            else
            {
                bounds.Encapsulate(c.bounds);
            }
        }

        ModLog.Verbose(
            $"BoulderTestHooks.BoundsOf: {go.name} {colliders.Length} collider(s) -> {bounds.size} at {bounds.center}");
        return bounds;
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > MinFlatLength ? v.normalized : Vector3.forward;
    }
}
