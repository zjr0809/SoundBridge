import java.nio.ByteBuffer;
import java.nio.ByteOrder;

final class Protocol {
    static final int MAGIC = 0x534E4442; // "SNDB"
    static final byte VERSION = 1;
    static final int HEADER_BYTES = 40;
    static final byte TYPE_HELLO = 1;
    static final byte TYPE_ACK = 2;
    static final byte TYPE_AUDIO = 3;
    static final byte TYPE_STOP = 4;
    static final int SAMPLE_RATE = 48_000;
    static final int CHANNELS = 2;
    static final int BITS = 16;
    static final int FRAMES_PER_PACKET = 240;
    static final int DEFAULT_PORT = 47_832;

    private Protocol() {
    }

    static byte[] makePacket(byte type, long sequence, byte[] payload) {
        byte[] packet = new byte[HEADER_BYTES + (payload == null ? 0 : payload.length)];
        ByteBuffer buffer = ByteBuffer.wrap(packet).order(ByteOrder.BIG_ENDIAN);
        buffer.putInt(MAGIC);
        buffer.put(VERSION);
        buffer.put(type);
        buffer.putShort((short) HEADER_BYTES);
        buffer.putLong(sequence);
        buffer.putLong(System.nanoTime());
        buffer.putInt(SAMPLE_RATE);
        buffer.putShort((short) CHANNELS);
        buffer.putShort((short) BITS);
        buffer.putInt(payload == null ? 0 : payload.length);
        buffer.putInt(0);
        if (payload != null && payload.length > 0) {
            buffer.put(payload);
        }
        return packet;
    }

    static Header parse(byte[] data, int length) {
        if (length < HEADER_BYTES) {
            return null;
        }
        ByteBuffer buffer = ByteBuffer.wrap(data, 0, length).order(ByteOrder.BIG_ENDIAN);
        if (buffer.getInt() != MAGIC || buffer.get() != VERSION) {
            return null;
        }
        byte type = buffer.get();
        int headerBytes = Short.toUnsignedInt(buffer.getShort());
        long sequence = buffer.getLong();
        long sentAt = buffer.getLong();
        int sampleRate = buffer.getInt();
        int channels = Short.toUnsignedInt(buffer.getShort());
        int bits = Short.toUnsignedInt(buffer.getShort());
        int payloadBytes = buffer.getInt();
        buffer.getInt(); // reserved
        if (headerBytes != HEADER_BYTES
                || payloadBytes < 0
                || HEADER_BYTES + payloadBytes > length) {
            return null;
        }
        return new Header(
                type,
                sequence,
                sentAt,
                sampleRate,
                channels,
                bits,
                HEADER_BYTES,
                payloadBytes);
    }

    record Header(
            byte type,
            long sequence,
            long sentAt,
            int sampleRate,
            int channels,
            int bits,
            int payloadOffset,
            int payloadBytes) {
    }
}
