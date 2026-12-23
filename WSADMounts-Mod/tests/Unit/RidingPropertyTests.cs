// RidingPropertyTests.cs - Property tests (FsCheck) of the clip times, the attack order and the clip search

using System;
using System.Collections.Generic;
using System.Linq;
using FsCheck;
using WSADMounts.Features.Riding.Domain;
using WSADMounts.Tests.Common;

namespace WSADMounts.Tests.Unit;

/// <summary>
///     Property tests (FsCheck): a clip time never leaves its clip, a mount in the air never plays the landing, the
///     heavy attacks come round in turn, and the walk clip is only ever a walk clip.
/// </summary>
[TestFixture]
public class RidingPropertyTests
{
    private static Gen<float> Seconds(int most)
    {
        return Gen.Choose(0, most * 1000).Select(i => i / 1000f);
    }

    [Test]
    public void NextPhase_StaysInsideTheClip_ForwardsAndBackwards()
    {
        Props.Check(Prop.ForAll(Seconds(10).ToArbitrary(), Seconds(2).ToArbitrary(), Props.GameFloat(3f).ToArbitrary(),
            (phase, delta, rate) => new[] { 0.5f, 1f, 1.37f }.All(length =>
            {
                float next = BackwardWalkRules.NextPhase(phase, delta, length, rate);
                return next >= 0f && next <= length;
            })));
    }

    [Test]
    public void JumpTime_IsFinishedOrInsideTheClip()
    {
        Gen<(float Time, float Delta, float Elapsed)> jump = from t in Gen.Choose(0, 1700)
                                                             from d in Gen.Choose(0, 200)
                                                             from e in Gen.Choose(0, 8000)
                                                             select (t / 1000f, d / 1000f, e / 1000f);
        Props.Check(Prop.ForAll(jump.ToArbitrary(), Arb.From<bool>(), Arb.From<bool>(), (j, onGround, left) =>
        {
            float next = JumpClipRules.NextTime(j.Time, j.Delta, onGround, left, j.Elapsed);
            return Math.Abs(next - JumpClipRules.Finished) < 0.0001f || (next >= 0f && next < JumpClipRules.EndTime);
        }));
    }

    [Test]
    public void JumpTime_InTheAirNeverPassesTheHoldPose()
    {
        Props.Check(Prop.ForAll(Gen.Choose(0, 1260).ToArbitrary(), Gen.Choose(0, 200).ToArbitrary(),
            Gen.Choose(0, 5999).ToArbitrary(), (time, delta, elapsed) =>
                JumpClipRules.NextTime(time / 1000f, delta / 1000f, false, true, elapsed / 1000f) <=
                JumpClipRules.HoldTime));
    }

    [Test]
    public void NextHeavy_EveryHeavyAttackComesOnce_BeforeOneComesAgain()
    {
        Props.Check(Prop.ForAll(Gen.Choose(2, 12).ToArbitrary(), Gen.Choose(-3, 20).ToArbitrary(), (count, start) =>
        {
            var seen = new List<int>();
            int last = start;
            for (int i = 1; i < count; i++)
            {
                last = MountActionRules.NextHeavy(count, last);
                seen.Add(last);
            }

            return seen.OrderBy(i => i).SequenceEqual(Enumerable.Range(1, count - 1));
        }));
    }

    [Test]
    public void PickWalkClip_IsAWalkClipOrNone_InAnyList()
    {
        var name = Gen.OneOf(Gen.Elements("Walk", "walk_2", "Walk left", "Walk turn", "WalkSlow", "Idle", null),
            Props.TextFrom("walkWALK_ ()123", 8));
        Props.Check(Prop.ForAll(Gen.ListOf(name).Select(l => l.ToList()).ToArbitrary(), names =>
        {
            int found = BackwardWalkRules.PickWalkClip(names);
            return found == -1
                ? !names.Any(n => n != null && n.Trim().ToLowerInvariant() == "walk")
                : names[found].Trim().ToLowerInvariant().StartsWith("walk", StringComparison.Ordinal);
        }));
    }
}
