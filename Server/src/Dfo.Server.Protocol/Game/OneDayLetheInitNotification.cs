using Dfo.Server.Data.Characters;
using Dfo.Server.Data.Networking;

namespace Dfo.Server.Protocol.Game;

/// <summary>S2C NOTI 0x00B4 (ONE_DAY_LETHE_INIT): Lethe contract snapshot/expiry popup.</summary>
/// <remarks>
/// Confirmed from A21 RVA 0x00D67A10: body is 2 bytes (<c>u8 kind</c>, <c>u8 param</c>).
/// Kind 1 displays DSTR 0x11606 (expired); kind 2 formats DSTR 0x0B41B with the 1-based skill page number.
/// </remarks>
public sealed record OneDayLetheInitNotification(OneDayLetheInitKind Kind, byte Param) : IGameNotiMessage
{
    public ServerMessageType MessageType => ServerMessageType.GameOneDayLetheInit;
}

internal sealed class OneDayLetheInitEncoder : GameNotiMessageEncoder<OneDayLetheInitNotification>
{
    protected override IReadOnlyList<GameMessagePayload> EncodePayloads(OneDayLetheInitNotification message) =>
        OnePayload(message, new byte[] { (byte)message.Kind, message.Param });
}
