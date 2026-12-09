// MountOverrideTests.cs - what the player chose for one mount prefab decides which parts of the mod act on it

using System;
using System.Collections.Generic;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Domain;

namespace WSADMounts.Tests.Unit;

/// <summary>User 2026-12-09: per-mount choices - Disable All, or single parts off, for one mount prefab.</summary>
public class MountOverrideTests
{
    [Test]
    public void Default_DisablesNothing()
    {
        MountOverride none = default;

        Assert.Multiple(() =>
        {
            Assert.That(none.Allows(MountFunction.Controls), Is.True);
            Assert.That(none.Allows(MountFunction.Jump), Is.True);
            Assert.That(none.Allows(MountFunction.Attack), Is.True);
            Assert.That(none.Allows(MountFunction.Sprint), Is.True);
        });
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void DisableAll_SwitchesEveryPartOff_EvenWithTheSingleBoxesOff(int function)
    {
        var all = new MountOverride(true, false, false, false, false);

        Assert.That(all.Allows((MountFunction)function), Is.False);
    }

    [Test]
    public void SingleBoxes_SwitchOnlyTheirOwnPartOff()
    {
        Assert.Multiple(() =>
        {
            var controls = new MountOverride(false, true, false, false, false);
            Assert.That(controls.Allows(MountFunction.Controls), Is.False);
            Assert.That(controls.Allows(MountFunction.Jump), Is.True);
            Assert.That(controls.Allows(MountFunction.Attack), Is.True);
            Assert.That(controls.Allows(MountFunction.Sprint), Is.True);

            var jump = new MountOverride(false, false, true, false, false);
            Assert.That(jump.Allows(MountFunction.Jump), Is.False);
            Assert.That(jump.Allows(MountFunction.Controls), Is.True);

            var attack = new MountOverride(false, false, false, true, false);
            Assert.That(attack.Allows(MountFunction.Attack), Is.False);
            Assert.That(attack.Allows(MountFunction.Jump), Is.True);

            var sprint = new MountOverride(false, false, false, false, true);
            Assert.That(sprint.Allows(MountFunction.Sprint), Is.False);
            Assert.That(sprint.Allows(MountFunction.Attack), Is.True);
        });
    }

    [Test]
    public void UnknownPart_IsNotSwitchedOff()
    {
        var all = new MountOverride(false, true, true, true, true);

        Assert.That(all.Allows((MountFunction)99), Is.True);
    }

    [Test]
    public void Properties_KeepTheirValues()
    {
        var o = new MountOverride(true, false, true, false, true);

        Assert.Multiple(() =>
        {
            Assert.That(o.DisableAll, Is.True);
            Assert.That(o.NoControls, Is.False);
            Assert.That(o.NoJump, Is.True);
            Assert.That(o.NoAttack, Is.False);
            Assert.That(o.NoSprint, Is.True);
        });
    }

    [Test]
    public void Constructor_WhenDebugLoggingIsOn_LogsTheChoices()
    {
        var lines = new List<string>();
        Action<string> oldSink = RuleLog.Sink;
        Func<bool> oldOn = RuleLog.DebugOn;
        RuleLog.Sink = lines.Add;
        RuleLog.DebugOn = () => true;
        try
        {
            RuleLog.ForgetPacing();
            _ = new MountOverride(true, false, true, false, true);
        }
        finally
        {
            RuleLog.Sink = oldSink;
            RuleLog.DebugOn = oldOn;
        }

        Assert.That(lines, Has.Some.Contains("disableAll=True, controls off=False, jump off=True"));
    }
}
