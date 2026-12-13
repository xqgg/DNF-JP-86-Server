using System.Net;
using Dfo.Server.Application.Users;
using Dfo.Server.Data.OnlineUsers;
using Microsoft.Extensions.Configuration;

namespace Dfo.Server.Application.Tests.OnlineUsers;

public sealed class SessionEndpointPolicyTests
{
    [Fact]
    public void A_split_exit_needs_the_exact_approved_pair_and_port()
    {
        var policy = new SessionEndpointPolicy(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Networking:TrustedPeerRoutes:0:Tcp"] = "203.0.113.9",
                ["Networking:TrustedPeerRoutes:0:Inner"] = "192.168.1.9",
                ["Networking:TrustedPeerRoutes:0:Outer"] = "198.51.100.7",
                ["Networking:TrustedPeerRoutes:0:Port"] = "5064",
            }).Build());
        var report = new SessionEndpoint(3, new(192, 168, 1, 9), new(198, 51, 100, 7), 5064, 512);
        var tcp = IPAddress.Parse("203.0.113.9");
        Assert.Equal(report, policy.Observe(report, tcp).Published);
        Assert.Null(policy.Observe(report with { Port = 5065 }, tcp).Published);
        Assert.Null(policy.Observe(report with { InnerAddress = new(10, 1, 1, 1) }, tcp).Published);
        Assert.Null(policy.Observe(report, IPAddress.Parse("203.0.113.8")).Published);
        Assert.Null(policy.Observe(report, IPAddress.IPv6Any).Published);
        Assert.Null(policy.Observe(report, null).Published);
        Assert.Null(policy.Observe(report with { Port = 0 }, IPAddress.Loopback).Published);
        foreach (ushort port in new ushort[] { 5063, 5064 })
        {
            var local = policy.Observe(report with { NatType = 5, Port = port }, IPAddress.IPv6Loopback);
            Assert.Equal(new SessionEndpoint(0, new(127, 0, 0, 1), new(127, 0, 0, 1), port, 1500),
                local.Published);
        }
    }
}
