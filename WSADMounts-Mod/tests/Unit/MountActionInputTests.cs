// MountActionInputTests.cs - every single press counts as a press

using WSADMounts.Features.Riding.Domain;

namespace WSADMounts.Tests.Unit;

/// <summary>
///     The patch returns at once without a press, so each of the five presses alone has to count
///     (per-file limit 85 %, user 2026-12-22).
/// </summary>
public class MountActionInputTests
{
    [TestCase(true, false, false, false, false, true)]
    [TestCase(false, true, false, false, false, true)]
    [TestCase(false, false, true, false, false, true)]
    [TestCase(false, false, false, true, false, true)]
    [TestCase(false, false, false, false, true, true)]
    [TestCase(false, false, false, false, false, false)]
    public void AnyPress_IsTrueForEachPressAlone(bool jump, bool attack, bool secondary, bool dodge, bool tertiary,
        bool expected)
    {
        var input = new MountActionInput(jump, attack, secondary, dodge, new MountSwitches(true, true, true), tertiary);

        Assert.That(input.AnyPress, Is.EqualTo(expected));
    }
}
