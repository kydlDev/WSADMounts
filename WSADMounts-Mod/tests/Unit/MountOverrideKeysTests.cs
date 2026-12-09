// MountOverrideKeysTests.cs - the naming rules of the per-mount settings

using System.Collections.Generic;
using WSADMounts.Features.Riding.Domain;

namespace WSADMounts.Tests.Unit;

/// <summary>User 2026-12-09: [Mounts] AdjustedMounts and the "Mount - prefab" sections.</summary>
public class MountOverrideKeysTests
{
    [TestCase("Lox", "Mount - Lox")]
    [TestCase("  Asksvin ", "Mount - Asksvin")]
    [TestCase(null, "Mount - ")]
    public void SectionOf_PutsThePrefabAfterThePrefix(string prefab, string expected)
    {
        Assert.That(MountOverrideKeys.SectionOf(prefab), Is.EqualTo(expected));
    }

    [TestCase("Lox", true)]
    [TestCase("MyMod_Horse", true)]
    [TestCase("  Lox  ", true)]
    [TestCase("", false)]
    [TestCase(null, false)]
    [TestCase("two words", false)]
    [TestCase("a[b", false)]
    [TestCase("a]b", false)]
    [TestCase("a=b", false)]
    [TestCase("a,b", false)]
    [TestCase("a;b", false)]
    [TestCase("a\\b", false)]
    public void IsValidName_AcceptsOneWordWithoutTheCharactersAConfigCannotHold(string name, bool expected)
    {
        Assert.That(MountOverrideKeys.IsValidName(name), Is.EqualTo(expected));
    }

    [Test]
    public void IsValidName_RefusesAnythingLongerThanTheLimit()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MountOverrideKeys.IsValidName(new string('a', MountOverrideKeys.MaxNameLength)), Is.True);
            Assert.That(MountOverrideKeys.IsValidName(new string('a', MountOverrideKeys.MaxNameLength + 1)), Is.False);
        });
    }

    [Test]
    public void ParseList_KeepsTheOrder_AndDropsRepeatsInAnyLetterCaseAndBadNames()
    {
        List<string> names = MountOverrideKeys.ParseList("Lox, asksvin ; LOX,, two words ,Moose");

        Assert.That(names, Is.EqualTo(new[] { "Lox", "asksvin", "Moose" }));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void ParseList_OfNothing_IsEmpty(string csv)
    {
        Assert.That(MountOverrideKeys.ParseList(csv), Is.Empty);
    }

    [TestCase("Lox(Clone)", "Lox")]
    [TestCase("Lox (Clone)", "Lox")]
    [TestCase("Lox", "Lox")]
    [TestCase("  Moose  ", "Moose")]
    [TestCase(null, "")]
    public void NameOf_RemovesTheCloneSuffixTheGameAdds(string objectName, string expected)
    {
        Assert.That(MountOverrideKeys.NameOf(objectName), Is.EqualTo(expected));
    }

    [Test]
    public void Keys_AreTheEntryNamesOfASection()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MountOverrideKeys.DisableAllKey, Is.EqualTo("Disable All"));
            Assert.That(MountOverrideKeys.ControlsKey, Is.EqualTo("Disable Custom Controls"));
            Assert.That(MountOverrideKeys.JumpKey, Is.EqualTo("Disable Mount Jump"));
            Assert.That(MountOverrideKeys.AttackKey, Is.EqualTo("Disable Mount Attack"));
            Assert.That(MountOverrideKeys.SprintKey, Is.EqualTo("Disable Mount Sprint"));
            Assert.That(MountOverrideKeys.SectionPrefix, Is.EqualTo("Mount - "));
        });
    }
}
