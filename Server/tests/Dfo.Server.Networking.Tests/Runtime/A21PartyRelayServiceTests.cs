using System.Net;
using System.Net.Sockets;
using Dfo.Server.Abstractions.Networking;
using Dfo.Server.Data.Characters;
using Dfo.Server.Data.OnlineUsers;
using Dfo.Server.Data.Parties;
using Dfo.Server.Networking.Runtime;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dfo.Server.Networking.Tests.Runtime;

[Trait("Category", "Unit")]
public sealed class A21PartyRelayServiceTests
{
    [Fact]
    public async Task Incomplete_hello_expires_and_stop_releases_the_listener_and_pending_reads()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var ct = deadline.Token;
        var access = new NoGrants();
        var port = TestTcpPorts.Allocate();
        using var service = Create(port, access);
        await service.StartAsync(ct);
        Assert.Equal(port, access.Port);
        using var stalled = new TcpClient();
        await stalled.ConnectAsync(IPAddress.Loopback, port, ct);
        await stalled.GetStream().WriteAsync(new byte[] { 0, 0, 12 }, ct);
        Assert.Equal(0, await stalled.GetStream().ReadAsync(new byte[1], ct));
        using var pending = new TcpClient();
        await pending.ConnectAsync(IPAddress.Loopback, port, ct);
        await service.StopAsync(ct);
        Assert.Null(access.Port);
        using var replacement = Create(port, access);
        await replacement.StartAsync(ct);
        Assert.Equal(port, access.Port);
        await replacement.StopAsync(ct);
        Assert.Null(access.Port);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(65536)]
    public async Task Invalid_listener_never_offers_a_login_identity(int port)
    {
        var access = new NoGrants();
        using var service = Create(port, access);
        await service.StartAsync(CancellationToken.None);
        Assert.Null(access.Port);
        await service.StopAsync(CancellationToken.None);
    }

    private static A21PartyRelayService Create(int port, NoGrants access) =>
        new(IPAddress.Loopback, port, access, NullLogger<A21PartyRelayService>.Instance);

    private sealed class NoGrants : IPartyRelayAccess
    {
        public int? Port { get; private set; }
        public void Listening(int? port) => Port = port;
        public GameSessionIdentity? Resolve(int identity, IPAddress address) => null;
        public bool IsCurrent(GameSessionIdentity session) => false;
        public bool TryRoute(GameSessionIdentity sender, CharacterId destination, out CharacterId source,
            out GameSessionIdentity recipient, out PartyKey party) => throw new InvalidOperationException();
    }
}
