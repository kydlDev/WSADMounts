// MountActionRulesTests.cs - what a rider's jump, attack, secondary and dodge press does

using System;
using WSADMounts.Features.Riding.Domain;

namespace WSADMounts.Tests.Unit;

/// <summary>
///     D-037: what a rider's jump / attack / secondary / dodge press does, and which presses no longer dismount.
/// </summary>
public class MountActionRulesTests
{
    private static MountActionDecision Decide(bool jump, bool attack, bool secondary, bool dodge, bool jumpOn = true,
        bool attackOn = true, bool controlsOn = true)
    {
        return MountActionRules.Decide(new MountActionInput(jump, attack, secondary, dodge,
            new MountSwitches(jumpOn, attackOn, controlsOn)));
    }

    [Test]
    public void NoPress_NothingTaken()
    {
        MountActionDecision d = Decide(false, false, false, false);
        Assert.That(d.Action, Is.EqualTo(MountActionKind.None));
        Assert.That(d.AnyTaken, Is.False);
        Assert.That(d.Reason, Is.EqualTo(MountActionRules.NoPress));
    }

    [Test]
    public void Jump_On_MountJumps_NoDismount()
    {
        MountActionDecision d = Decide(true, false, false, false);
        Assert.That(d.Action, Is.EqualTo(MountActionKind.Jump));
        Assert.That(d.TakeJump, Is.True);
        Assert.That(d.Reason, Is.EqualTo(MountActionRules.Jump));
    }

    [Test]
    public void Jump_Off_LeftToTheGame_WhichDismounts()
    {
        MountActionDecision d = Decide(true, false, false, false, false);
        Assert.That(d.Action, Is.EqualTo(MountActionKind.None));
        Assert.That(d.TakeJump, Is.False);
        Assert.That(d.Reason, Is.EqualTo(MountActionRules.Game));
    }

    [Test]
    public void Attack_On_LightAttack()
    {
        MountActionDecision d = Decide(false, true, false, false);
        Assert.That(d.Action, Is.EqualTo(MountActionKind.LightAttack));
        Assert.That(d.TakeAttack, Is.True);
        Assert.That(d.TakeSecondary, Is.False);
    }

    [Test]
    public void Secondary_On_HeavyAttack()
    {
        MountActionDecision d = Decide(false, false, true, false);
        Assert.That(d.Action, Is.EqualTo(MountActionKind.HeavyAttack));
        Assert.That(d.TakeSecondary, Is.True);
        Assert.That(d.TakeAttack, Is.False);
    }

    [Test]
    public void Attacks_Off_LeftToTheGame()
    {
        MountActionDecision d = Decide(false, true, true, false, attackOn: false);
        Assert.That(d.Action, Is.EqualTo(MountActionKind.None));
        Assert.That(d.TakeAttack, Is.False);
        Assert.That(d.TakeSecondary, Is.False);
    }

    [Test]
    public void Dodge_ControlsOn_TakenWithoutAction_ControlsOff_LeftToTheGame()
    {
        MountActionDecision on = Decide(false, false, false, true);
        Assert.That(on.Action, Is.EqualTo(MountActionKind.None));
        Assert.That(on.TakeDodge, Is.True);
        Assert.That(on.Reason, Is.EqualTo(MountActionRules.DodgeOnly));

        MountActionDecision off = Decide(false, false, false, true, controlsOn: false);
        Assert.That(off.TakeDodge, Is.False);
        Assert.That(off.Reason, Is.EqualTo(MountActionRules.Game));
    }

    [Test]
    public void SeveralPresses_OneAction_AttackFirst_AllTaken()
    {
        MountActionDecision d = Decide(true, true, true, true);
        Assert.That(d.Action, Is.EqualTo(MountActionKind.LightAttack));
        Assert.That(d.TakeJump && d.TakeAttack && d.TakeSecondary && d.TakeDodge, Is.True);

        MountActionDecision jumpAndHeavy = Decide(true, false, true, false);
        Assert.That(jumpAndHeavy.Action, Is.EqualTo(MountActionKind.HeavyAttack));
        Assert.That(jumpAndHeavy.TakeJump, Is.True);
    }

    [Test]
    public void JumpOff_AttackOn_OnlyAttackTaken()
    {
        MountActionDecision d = Decide(true, true, false, false, false);
        Assert.That(d.Action, Is.EqualTo(MountActionKind.LightAttack));
        Assert.That(d.TakeJump, Is.False);
        Assert.That(d.TakeAttack, Is.True);
    }

    // Lox: 2 attacks (Bite, Stomp); Moose / Asksvin: 3 (light + 2 heavy)
    [TestCase(2, 0, 1)]
    [TestCase(2, 1, 1)]
    [TestCase(3, 0, 1)]
    [TestCase(3, 1, 2)]
    [TestCase(3, 2, 1)]
    [TestCase(4, 3, 1)]
    [TestCase(3, 7, 1)]
    [TestCase(3, -1, 1)]
    [TestCase(1, 0, 0)]
    [TestCase(0, 0, -1)]
    [TestCase(-2, 0, -1)]
    public void NextHeavy_CyclesThroughTheAttacksAfterTheLightOne(int count, int last, int expected)
    {
        Assert.That(MountActionRules.NextHeavy(count, last), Is.EqualTo(expected));
    }

    [Test]
    public void Decision_ToString_NamesActionAndTakenPresses()
    {
        string text = Decide(true, false, false, false).ToString();
        Assert.That(text, Does.Contain("action=Jump"));
        Assert.That(text, Does.Contain("jump=True"));
        Assert.That(new MountActionInput(true, false, true, false, new MountSwitches(true, false, true)).ToString(),
            Is.EqualTo(
                "jump=True attack=False secondary=True dodge=False tertiary=False jumpOn=True attackOn=False " +
                "controlsOn=True attackStyle=Cycle"));
    }

    private static MountActionDecision Own(bool attack, bool secondary, bool tertiary, bool attackOn = true,
        MountAttackStyle style = MountAttackStyle.OwnKeys, bool jump = false)
    {
        return MountActionRules.Decide(new MountActionInput(jump, attack, secondary, false,
            new MountSwitches(true, attackOn, true, style), tertiary));
    }

    [Test]
    public void OwnKeys_Secondary_IsTheSecondAttack_NotTheCycle()
    {
        MountActionDecision d = Own(false, true, false);
        Assert.That(d.Action, Is.EqualTo(MountActionKind.SecondaryAttack));
        Assert.That(d.TakeSecondary, Is.True);
        Assert.That(d.Reason, Is.EqualTo(MountActionRules.SecondaryOwn));
    }

    [Test]
    public void OwnKeys_TertiaryKey_IsTheThirdAttack_AndNeedsNoGamePress()
    {
        MountActionDecision d = Own(false, false, true);
        Assert.That(d.Action, Is.EqualTo(MountActionKind.TertiaryAttack));
        Assert.That(d.TakeTertiary, Is.True);
        Assert.That(d.AnyTaken, Is.False);
        Assert.That(d.Reason, Is.EqualTo(MountActionRules.Tertiary));
    }

    [Test]
    public void OwnKeys_AttackBeatsSecondaryBeatsTertiaryBeatsJump()
    {
        Assert.That(Own(true, true, true, jump: true).Action, Is.EqualTo(MountActionKind.LightAttack));
        Assert.That(Own(false, true, true, jump: true).Action, Is.EqualTo(MountActionKind.SecondaryAttack));
        MountActionDecision tertiaryAndJump = Own(false, false, true, jump: true);
        Assert.That(tertiaryAndJump.Action, Is.EqualTo(MountActionKind.TertiaryAttack));
        Assert.That(tertiaryAndJump.TakeJump, Is.True);
    }

    [Test]
    public void TertiaryKey_IsIgnored_InTheCycleStyle_AndWhenTheMountAttackIsOff()
    {
        MountActionDecision cycle = Own(false, false, true, style: MountAttackStyle.Cycle);
        Assert.That(cycle.Action, Is.EqualTo(MountActionKind.None));
        Assert.That(cycle.TakeTertiary, Is.False);
        Assert.That(cycle.Reason, Is.EqualTo(MountActionRules.Game));

        MountActionDecision off = Own(false, true, true, false);
        Assert.That(off.Action, Is.EqualTo(MountActionKind.None));
        Assert.That(off.TakeTertiary, Is.False);
        Assert.That(off.TakeSecondary, Is.False);
    }

    [Test]
    public void CycleStyle_Secondary_StillCyclesTheHeavyAttacks()
    {
        MountActionDecision d = Own(false, true, false, style: MountAttackStyle.Cycle);
        Assert.That(d.Action, Is.EqualTo(MountActionKind.HeavyAttack));
        Assert.That(d.Reason, Is.EqualTo(MountActionRules.Secondary));
    }

    // Lox: 2 attacks (Bite, Stomp); Moose / Asksvin: 3; a mount with one attack falls back to it on the secondary key
    [TestCase("SecondaryAttack", 3, 1)]
    [TestCase("SecondaryAttack", 2, 1)]
    [TestCase("SecondaryAttack", 1, 0)]
    [TestCase("SecondaryAttack", 0, -1)]
    [TestCase("TertiaryAttack", 3, 2)]
    [TestCase("TertiaryAttack", 4, 2)]
    [TestCase("TertiaryAttack", 2, -1)]
    [TestCase("TertiaryAttack", 0, -1)]
    [TestCase("LightAttack", 3, -1)]
    [TestCase("HeavyAttack", 3, -1)]
    public void OwnKeyIndex_PicksTheAttackOfTheKey(string kindName, int count, int expected)
    {
        var kind = (MountActionKind)Enum.Parse(typeof(MountActionKind), kindName);

        Assert.That(MountActionRules.OwnKeyIndex(kind, count), Is.EqualTo(expected));
    }

    [Test]
    public void TertiaryPress_CountsAsAPress_AndShowsInTheInputText()
    {
        var input = new MountActionInput(false, false, false, false,
            new MountSwitches(true, true, true, MountAttackStyle.OwnKeys), true);
        Assert.That(input.AnyPress, Is.True);
        Assert.That(input.ToString(), Does.Contain("tertiary=True"));
    }
}
