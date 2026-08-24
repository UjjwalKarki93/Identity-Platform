namespace Identity.UnitTests;

public class AssemblyMarkerTests
{
    [Fact]
    public void Domain_Assembly_Loads()
    {
        Assert.Equal("Identity.Domain", typeof(Identity.Domain.AssemblyMarker).Assembly.GetName().Name);
    }

    [Fact]
    public void Application_Assembly_Loads()
    {
        Assert.Equal("Identity.Application", typeof(Identity.Application.AssemblyMarker).Assembly.GetName().Name);
    }

    [Fact]
    public void Contracts_Assembly_Loads()
    {
        Assert.Equal("Identity.Contracts", typeof(Identity.Contracts.AssemblyMarker).Assembly.GetName().Name);
    }
}
