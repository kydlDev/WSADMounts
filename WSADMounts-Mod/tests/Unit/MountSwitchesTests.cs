// MountSwitchesTests.cs - the mount-action switches keep what they were given

using System;
using System.Collections.Generic;
using WSADMounts.Core;
using WSADMounts.Features.Riding.Domain;

namespace WSADMounts.Tests.Unit;

/// <summary>D-037: the three switches that decide the mount actions keep what they were given.</summary>
public class MountSwitchesTests
{
    [TestCase(true, false, true)]
    [TestCase(false, true, false)]
    public void Switches_KeepTheirValues(bool jump, bool attack, bool controls)
    {
        var switches = new MountSwitches(jump, attack, controls);

        Assert.Multiple(() =>
        {
            Assert.That(switches.JumpOn, Is.EqualTo(jump));
            Assert.That(switches.AttackOn, Is.EqualTo(attack));
            Assert.That(switches.ControlsOn, Is.EqualTo(controls));
        });
    }

    [Test]
    public void Constructor_WhenDebugLoggingIsOn_LogsTheValuesItWasGiven()
    {
        var lines = new List<string>();
        Action<string> oldSink = RuleLog.Sink;
        Func<bool> oldOn = RuleLog.DebugOn;
        RuleLog.Sink = lines.Add;
        RuleLog.DebugOn = () => true;
        try
        {
            RuleLog.ForgetPacing();
            _ = new MountSwitches(true, false, true);
        }
        finally
        {
            RuleLog.Sink = oldSink;
            RuleLog.DebugOn = oldOn;
        }

        Assert.That(lines, Has.Some.Contains("jump=True, attack=False, controls=True, attackStyle=Cycle"));
    }

    [Test]
    public void AttackStyle_DefaultsToCycle_AndKeepsTheGivenStyle()
    {
        Assert.That(new MountSwitches(true, true, true).AttackStyle, Is.EqualTo(MountAttackStyle.Cycle));
        Assert.That(new MountSwitches(true, true, true, MountAttackStyle.OwnKeys).AttackStyle,
            Is.EqualTo(MountAttackStyle.OwnKeys));
    }

    [Test]
    public void ToString_NamesEverySwitch()
    {
        Assert.That(new MountSwitches(true, false, true).ToString(),
            Is.EqualTo("jumpOn=True attackOn=False controlsOn=True attackStyle=Cycle"));
        Assert.That(new MountSwitches(false, true, false, MountAttackStyle.OwnKeys).ToString(),
            Is.EqualTo("jumpOn=False attackOn=True controlsOn=False attackStyle=OwnKeys"));
    }
}
