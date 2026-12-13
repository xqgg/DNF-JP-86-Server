using System.Net;
using System.Net.Sockets;
using Dfo.Server.Data.OnlineUsers;
using Microsoft.Extensions.Configuration;

namespace Dfo.Server.Application.Users;

internal sealed class SessionEndpointPolicy
{
    private readonly HashSet<(SessionIpv4Address Tcp, SessionIpv4Address Inner, SessionIpv4Address Outer, ushort Port)> routes = [];

    internal SessionEndpointPolicy(IConfiguration? configuration = null)
    {
        if (configuration is null) return;
        foreach (var item in configuration.GetSection("Networking:TrustedPeerRoutes").GetChildren())
        {
            if (Parse(item["Tcp"]) is { IsUsableUnicast: true } tcp
                && Parse(item["Inner"]) is { IsUsableUnicast: true } inner
                && Parse(item["Outer"]) is { IsUsableUnicast: true } outer
                && ushort.TryParse(item["Port"], out var port) && port != 0)
                routes.Add((tcp, inner, outer, port));
        }
    }

    internal SessionEndpointObservation Observe(SessionEndpoint report, IPAddress? remote)
    {
        var tcp = Address(remote);
        SessionEndpoint? published = null;
        if (tcp is { A: 127 } local && report.Port != 0)
        {
            // Multiple local A21 instances can report a virtual adapter after discovery times out.
            published = new(0, local, local, report.Port, 1500);
        }
        else if (tcp is { IsUsableUnicast: true } source && report.NatType is <= 6 and not 5
            && report.Port != 0 && SessionEndpoint.IsValidClientMtu(report.Mtu))
        {
            // Discovery has no authenticated link to a Game connection. A foreign UDP exit or
            // private adapter needs an exact deployment grant, even when its syntax is valid.
            if (routes.Contains((source, report.InnerAddress, report.OuterAddress, report.Port)))
                published = report;
            else if (report.OuterAddress == source)
                published = report with { InnerAddress = source };
        }
        return new(report, tcp, published);
    }

    private static SessionIpv4Address? Parse(string? value) =>
        IPAddress.TryParse(value, out var address) ? Address(address) : null;

    private static SessionIpv4Address? Address(IPAddress? address)
    {
        if (address is null) return null;
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (IPAddress.IsLoopback(address)) return new(127, 0, 0, 1);
        if (address.AddressFamily != AddressFamily.InterNetwork) return null;
        var bytes = address.GetAddressBytes();
        return new(bytes[0], bytes[1], bytes[2], bytes[3]);
    }
}
