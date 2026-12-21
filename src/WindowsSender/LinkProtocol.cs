using System.Buffers.Binary;

namespace SoundBridge;

internal static class LinkProtocol
{
    public const int Magic = 0x534E4442;
    public const byte Version = 1;
    public const int HeaderBytes = 40;
    public const byte TypeHello = 1;
    public const byte TypeAck = 2;
    public const byte TypeAudio = 3;
    public const byte TypeStop = 4;
    public const int SampleRate = 48_000;
    public const int Channels = 2;
    public const int Bits = 16;
    // 240 frames x 4 bytes + 40-byte app header + 28-byte UDP/IPv4 header
    // = 1,028 bytes, safely below the common 1,500-byte Ethernet MTU.
    public const int FramesPerPacket = 240;
    public const int DefaultPort = 47_832;
    public const int PacketMilliseconds = 5;
    public const int PacketsPerSecond = SampleRate / FramesPerPacket;

    public static byte[] MakePacket(byte type, long sequence, ReadOnlySpan<byte> payload)
    {
        var packet = new byte[HeaderBytes + payload.Length];
        var span = packet.AsSpan();
        BinaryPrimitives.WriteInt32BigEndian(span[0..], Magic);
        span[4] = Version;
        span[5] = type;
        BinaryPrimitives.WriteUInt16BigEndian(span[6..], HeaderBytes);
        BinaryPrimitives.WriteInt64BigEndian(span[8..], sequence);
        BinaryPrimitives.WriteInt64BigEndian(span[16..], DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        BinaryPrimitives.WriteInt32BigEndian(span[24..], SampleRate);
        BinaryPrimitives.WriteUInt16BigEndian(span[28..], Channels);
        BinaryPrimitives.WriteUInt16BigEndian(span[30..], Bits);
        BinaryPrimitives.WriteInt32BigEndian(span[32..], payload.Length);
        BinaryPrimitives.WriteInt32BigEndian(span[36..], 0);
        payload.CopyTo(span[HeaderBytes..]);
        return packet;
    }

    public static bool IsAck(ReadOnlySpan<byte> data, out long sequence)
    {
        sequence = 0;
        if (data.Length < HeaderBytes
            || BinaryPrimitives.ReadInt32BigEndian(data) != Magic
            || data[4] != Version
            || data[5] != TypeAck)
            return false;
        sequence = BinaryPrimitives.ReadInt64BigEndian(data[8..]);
        return true;
    }
}
