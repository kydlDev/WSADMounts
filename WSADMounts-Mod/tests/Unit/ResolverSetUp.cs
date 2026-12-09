
// ResolverSetUp.cs - installs the assembly resolver and the debug log for every test of this project

using System;
using WSADMounts.Core;
using WSADMounts.Tests.Common;

namespace WSADMounts.Tests.Unit;

/// <summary>
///     Installs the assembly resolver of the test process for every test of this project, and switches the debug log on
///     (into a sink that drops the lines) so that every rule runs its logging code too: a log line that throws or that
///     reads a wrong value would otherwise only show in the game.
/// </summary>
[SetUpFixture]
public sealed class ResolverSetUp
{
    private Action<string> _oldSink;
    private Func<bool> _oldOn;

    [OneTimeSetUp]
    public void Install()
    {
        GameAssemblyResolver.Install();
        _oldSink = RuleLog.Sink;
        _oldOn = RuleLog.DebugOn;
        RuleLog.Sink = _ => { };
        RuleLog.DebugOn = () => true;
    }

    [OneTimeTearDown]
    public void Remove()
    {
        RuleLog.Sink = _oldSink;
        RuleLog.DebugOn = _oldOn;
        GameAssemblyResolver.Remove();
    }
}
