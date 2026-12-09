// ResolverSetUp.cs - installs the assembly resolver of the test process for every test of this project

using WSADMounts.Tests.Common;

namespace WSADMounts.Tests.Integration;

/// <summary>Installs the assembly resolver of the test process for every test of this project.</summary>
[SetUpFixture]
public sealed class ResolverSetUp
{
    [OneTimeSetUp]
    public void Install()
    {
        GameAssemblyResolver.Install();
    }

    [OneTimeTearDown]
    public void Remove()
    {
        GameAssemblyResolver.Remove();
    }
}
