import java.util.TreeMap;
import javax.sound.sampled.AudioFormat;
import javax.sound.sampled.AudioSystem;
import javax.sound.sampled.DataLine;
import javax.sound.sampled.FloatControl;
import javax.sound.sampled.SourceDataLine;

final class PcmPlayer implements AutoCloseable {
    private static final int PREBUFFER_PACKETS = 5;
    private static final long MISSING_PACKET_MS = 14;
    private static final long IDLE_RESET_MS = 650;

    private final AudioFormat format = new AudioFormat(
            Protocol.SAMPLE_RATE,
            Protocol.BITS,
            Protocol.CHANNELS,
            true,
            false);
    private final Object gate = new Object();
    private final TreeMap<Long, byte[]> packets = new TreeMap<>();
    private final boolean playbackEnabled;
    private volatile boolean running;
    private volatile long lastPacketNanos;
    private volatile long packetsReceived;
    private volatile long packetsPlayed;
    private volatile long packetsDropped;
    private volatile boolean playing;
    private volatile String error = "";
    private Thread thread;
    private SourceDataLine line;

    PcmPlayer(boolean playbackEnabled) {
        this.playbackEnabled = playbackEnabled;
    }

    void start() {
        if (!playbackEnabled || running) {
            return;
        }
        running = true;
        thread = new Thread(this::run, "SoundBridge-Audio");
        thread.setDaemon(true);
        thread.start();
    }

    void enqueue(long sequence, byte[] pcm) {
        packetsReceived++;
        lastPacketNanos = System.nanoTime();
        if (!playbackEnabled) {
            packetsPlayed++;
            return;
        }
        synchronized (gate) {
            if (packets.size() > 40) {
                packets.pollFirstEntry();
                packetsDropped++;
            }
            packets.put(sequence, pcm);
            gate.notifyAll();
        }
    }

    void resetStream() {
        synchronized (gate) {
            packets.clear();
            gate.notifyAll();
        }
        if (line != null) {
            line.stop();
            line.flush();
        }
        playing = false;
    }

    long received() {
        return packetsReceived;
    }

    long played() {
        return packetsPlayed;
    }

    long dropped() {
        return packetsDropped;
    }

    boolean playing() {
        return playing && System.nanoTime() - lastPacketNanos < 500_000_000L;
    }

    String error() {
        return error;
    }

    private void run() {
        try {
            DataLine.Info info = new DataLine.Info(SourceDataLine.class, format);
            if (!AudioSystem.isLineSupported(info)) {
                throw new IllegalStateException("Mac 没有可用的 48 kHz 立体声输出设备");
            }
            line = (SourceDataLine) AudioSystem.getLine(info);
            line.open(format, Protocol.SAMPLE_RATE * 4 / 25); // 40 ms
            line.start();

            long expected = Long.MIN_VALUE;
            long missingSince = 0;
            while (running) {
                byte[] packet = null;
                synchronized (gate) {
                    if (expected == Long.MIN_VALUE) {
                        if (packets.size() < PREBUFFER_PACKETS) {
                            gate.wait(5);
                            continue;
                        }
                        expected = packets.firstKey();
                    }

                    packet = packets.remove(expected);
                    if (packet != null) {
                        expected++;
                        missingSince = 0;
                    } else {
                        Long next = packets.higherKey(expected);
                        long now = System.nanoTime();
                        if (missingSince == 0) {
                            missingSince = now;
                        }
                        if (next != null && now - missingSince > MISSING_PACKET_MS * 1_000_000L) {
                            packetsDropped += Math.max(1, next - expected);
                            expected = next;
                            packet = packets.remove(expected);
                            expected++;
                            missingSince = 0;
                        } else {
                            gate.wait(2);
                        }
                    }
                }

                if (packet != null) {
                    if (!playing) {
                        line.start();
                        playing = true;
                    }
                    line.write(packet, 0, packet.length);
                    packetsPlayed++;
                }

                if (packetsReceived > 0
                        && System.nanoTime() - lastPacketNanos > IDLE_RESET_MS * 1_000_000L) {
                    resetStream();
                    expected = Long.MIN_VALUE;
                }
            }
        } catch (InterruptedException ignored) {
            Thread.currentThread().interrupt();
        } catch (Exception error) {
            this.error = error.getMessage() == null
                    ? error.getClass().getSimpleName()
                    : error.getMessage();
            System.err.println("Audio output error: " + this.error);
        } finally {
            if (line != null) {
                line.stop();
                line.close();
            }
            playing = false;
        }
    }

    void setGainDb(float db) {
        SourceDataLine current = line;
        if (current == null) {
            return;
        }
        try {
            if (current.isControlSupported(FloatControl.Type.MASTER_GAIN)) {
                FloatControl gain = (FloatControl) current.getControl(FloatControl.Type.MASTER_GAIN);
                gain.setValue(Math.max(gain.getMinimum(), Math.min(gain.getMaximum(), db)));
            }
        } catch (IllegalArgumentException ignored) {
        }
    }

    @Override
    public void close() {
        running = false;
        synchronized (gate) {
            gate.notifyAll();
        }
        if (thread != null) {
            try {
                thread.join(1000);
            } catch (InterruptedException ignored) {
                Thread.currentThread().interrupt();
            }
        }
    }
}
