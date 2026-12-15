// RideValueTextTests.cs - the text of the ride input and the ride command (what the debug log prints)

using WSADMounts.Features.Riding.Domain;

namespace WSADMounts.Tests.Unit;

/// <summary>The one-line texts of <see cref="RideInput" /> and <see cref="RideCommand" /> name every value.</summary>
public class RideValueTextTests
{
    [Test]
    public void RideInput_ToString_NamesEveryValue()
    {
        var input = new RideInput(new RideVector(0.5f, -1f), new RideVector(0.25f, 0.75f), true, false, true, false);

        Assert.That(input.ToString(),
            Is.EqualTo("move=(0.5,-1) look=(0.25,0.75) run=True autoRunPressed=False block=True cruising=False"));
    }

    [Test]
    public void RideCommand_ToString_NamesEveryValue()
    {
        var command = new RideCommand(new RideVector(0f, 1f), new RideVector(0.5f, -1f), RideSpeed.Walk, true, false,
            "test-reason");

        Assert.That(command.ToString(),
            Is.EqualTo("test-reason: speed=Walk back=True face=(0,1) move=(0.5,-1) cruising=False"));
    }

    [Test]
    public void RideValues_WithTheSameFields_AreEqual()
    {
        var a = new RideInput(new RideVector(1f, 0f), new RideVector(0f, 1f), false, false, false, true);
        var b = new RideInput(new RideVector(1f, 0f), new RideVector(0f, 1f), false, false, false, true);
        var c = new RideInput(new RideVector(1f, 0f), new RideVector(0f, 1f), false, false, false, false);

        Assert.Multiple(() =>
        {
            Assert.That(a, Is.EqualTo(b));
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
            Assert.That(a, Is.Not.EqualTo(c));
        });
    }
}
