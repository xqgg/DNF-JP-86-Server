using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Dfo.Server.Abstractions.Networking;
using Dfo.Server.Data.Characters;
using Dfo.Server.Data.OnlineUsers;
using Dfo.Server.Data.Parties;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dfo.Server.Networking.Runtime;

/// <summary>Optional native A21 path 2. The discovery sockets never carry peer payloads.</summary>
internal sealed class A21PartyRelayService(IPAddress bind, int port, IPartyRelayAccess access,
    ILogger<A21PartyRelayService> logger) : BackgroundService
{
    private const int HeaderSize = 12;
    private const int MaxFrame = 8192;
    private const int Capacity = 1024;
    private readonly object gate = new();
    private readonly Dictionary<GameSessionIdentity, Peer> peers = [];
    private TcpListener? listener;

    private sealed class Peer(GameSessionIdentity session, int identity, TcpClient socket)
    {
        public GameSessionIdentity Session { get; } = session;
        public int Identity { get; } = identity;
        public Guid Connection { get; } = Guid.NewGuid();
        public TcpClient Socket { get; } = socket;
        public NetworkStream Stream { get; } = socket.GetStream();
        public SemaphoreSlim Writer { get; } = new(1, 1);
        public PartyKey LastParty { get; set; }
        public HashSet<Guid> Destinations { get; } = [];
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        if (port is < 1 or > ushort.MaxValue)
        {
            logger.LogWarning("Party relay disabled because the configured TCP port is invalid");
            return Task.CompletedTask;
        }
        var tcp = new TcpListener(bind, port);
        try
        {
            tcp.Start();
        }
        catch (SocketException ex)
        {
            tcp.Stop();
            logger.LogWarning(ex, "Party relay unavailable on TCP {Port}, retaining normal login", port);
            return Task.CompletedTask;
        }
        listener = tcp;
        access.Listening(port);
        logger.LogInformation("A21 party relay listening on TCP {Port}", port);
        return base.StartAsync(cancellationToken);
    }

    // BackgroundService may be stopped before its worker gets a first turn.
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        try { await base.StopAsync(cancellationToken).ConfigureAwait(false); }
        finally { ReleaseListener(); }
    }

    public override void Dispose()
    {
        base.Dispose();
        ReleaseListener();
    }

    private void ReleaseListener()
    {
        if (Interlocked.Exchange(ref listener, null) is not { } tcp) return;
        access.Listening(null);
        lock (gate) peers.Clear();
        tcp.Stop();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        if (listener is not { } tcp) return;
        var handlers = new List<Task>();
        var cleanup = RevokeAsync(lifetime.Token);
        try
        {
            while (!lifetime.IsCancellationRequested)
            {
                var socket = await tcp.AcceptTcpClientAsync(lifetime.Token).ConfigureAwait(false);
                handlers.RemoveAll(task => task.IsCompleted);
                if (handlers.Count >= Capacity)
                    socket.Dispose();
                else
                    handlers.Add(ServeAsync(socket, lifetime.Token));
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        catch (InvalidOperationException) when (stoppingToken.IsCancellationRequested) { }
        catch (SocketException ex)
        {
            logger.LogWarning(ex, "Party relay listener stopped, retaining normal login");
        }
        finally
        {
            ReleaseListener();
            await lifetime.CancelAsync().ConfigureAwait(false);
            await Task.WhenAll(handlers.Append(cleanup)).ConfigureAwait(false);
        }
    }

    private async Task RevokeAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                Peer[] snapshot;
                lock (gate) snapshot = peers.Values.ToArray();
                foreach (var stale in snapshot)
                {
                    if (access.IsCurrent(stale.Session)) continue;
                    stale.Socket.Dispose();
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private async Task ServeAsync(TcpClient socket, CancellationToken token)
    {
        using var client = socket;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        Peer? peer = null;
        try
        {
            client.NoDelay = true;
            var stream = client.GetStream();
            var bytes = new byte[MaxFrame];
            deadline.CancelAfter(TimeSpan.FromSeconds(5));
            await stream.ReadExactlyAsync(bytes.AsMemory(0, HeaderSize), deadline.Token).ConfigureAwait(false);
            var id = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(4));
            if (BinaryPrimitives.ReadUInt32LittleEndian(bytes) != 0x000C0000
                || BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8)) != id
                || client.Client.RemoteEndPoint is not IPEndPoint remote) return;
            if (access.Resolve(id, remote.Address) is not { } session) return;
            lock (gate)
            {
                if (listener is null || peers.ContainsKey(session) || !access.IsCurrent(session)) return;
                peer = new(session, id, socket);
                peers.Add(peer.Session, peer);
            }
            logger.LogInformation("Party relay bound session={Session} connection={Relay}",
                peer.Session.OnlineUserId, peer.Connection);
            while (!token.IsCancellationRequested)
            {
                deadline.CancelAfter(TimeSpan.FromMinutes(2));
                await stream.ReadExactlyAsync(bytes.AsMemory(0, HeaderSize), deadline.Token).ConfigureAwait(false);
                var length = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(2));
                if (BinaryPrimitives.ReadUInt16LittleEndian(bytes) != 1 || length is <= HeaderSize or > MaxFrame
                    || BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(4)) != id) return;
                var target = new CharacterId(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8)));
                deadline.CancelAfter(TimeSpan.FromSeconds(5));
                await stream.ReadExactlyAsync(bytes.AsMemory(HeaderSize, length - HeaderSize), deadline.Token)
                    .ConfigureAwait(false);
                await ForwardAsync(peer, target, bytes.AsMemory(0, length), deadline.Token).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException) { }
        finally
        {
            if (peer is not null)
            {
                lock (gate)
                    if (peers.GetValueOrDefault(peer.Session) == peer) peers.Remove(peer.Session);
                logger.LogInformation("Party relay closed session={Session} connection={Relay}",
                    peer.Session.OnlineUserId, peer.Connection);
            }
        }
    }

    private async Task ForwardAsync(Peer sender, CharacterId destination, Memory<byte> frame, CancellationToken token)
    {
        if (!access.TryRoute(sender.Session, destination, out var source, out var recipient, out var party)) return;
        Peer? target;
        lock (gate)
            if (!peers.TryGetValue(recipient, out target)) return;
        await target.Writer.WaitAsync(token).ConfigureAwait(false);
        try
        {
            // A write may have waited behind another party member. Never retain that earlier authorization.
            if (!access.TryRoute(sender.Session, destination, out var current, out var owner, out var key)
                || source != current || recipient != owner || party != key) return;
            lock (gate)
                if (peers.GetValueOrDefault(recipient) != target
                    || peers.GetValueOrDefault(sender.Session) != sender) return;

            // NOTI 000B names characters. A21 compares the incoming destination to LOGIN+5.
            BinaryPrimitives.WriteInt32LittleEndian(frame.Span[4..], source.Value);
            BinaryPrimitives.WriteInt32LittleEndian(frame.Span[8..], target.Identity);
            await target.Stream.WriteAsync(frame, token).ConfigureAwait(false);
            if (sender.LastParty != party || sender.Destinations.Count >= 16)
            {
                sender.Destinations.Clear();
                sender.LastParty = party;
            }
            if (sender.Destinations.Add(target.Connection))
                logger.LogInformation("Party relay forwarded party={Party} from={From} to={To}",
                    party.Value, sender.Connection, target.Connection);
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or OperationCanceledException)
        {
            // A partial write loses framing on this recipient only.
            target.Socket.Dispose();
        }
        finally
        {
            target.Writer.Release();
        }
    }
}
