import java.net.DatagramPacket;
import java.net.DatagramSocket;
import java.net.InetSocketAddress;
import java.net.SocketAddress;
import java.util.Arrays;

final class ReceiverService implements AutoCloseable {
    private final int port;
    private final PcmPlayer player;
    private final Object sendGate = new Object();
    private volatile boolean running;
    private volatile String source = "";
    private volatile String error = "";
    private volatile long lastHelloNanos;
    private Thread thread;
    private DatagramSocket socket;

    ReceiverService(int port, PcmPlayer player) {
        this.port = port;
        this.player = player;
    }

    void start() throws Exception {
        if (running) {
            return;
        }
        socket = new DatagramSocket(null);
        socket.setReuseAddress(true);
        socket.setReceiveBufferSize(1024 * 1024);
        socket.bind(new InetSocketAddress(port));
        running = true;
        thread = new Thread(this::run, "SoundBridge-UDP");
        thread.setDaemon(true);
        thread.start();
    }

    private void run() {
        byte[] buffer = new byte[8 * 1024];
        while (running) {
            try {
                DatagramPacket datagram = new DatagramPacket(buffer, buffer.length);
                socket.receive(datagram);
                Protocol.Header header = Protocol.parse(datagram.getData(), datagram.getLength());
                if (header == null) {
                    continue;
                }
                String packetSource = datagram.getAddress().getHostAddress() + ":" + datagram.getPort();
                if (!packetSource.equals(source)) {
                    // A Windows reconnect creates a new ephemeral UDP port and a new
                    // random sequence. Flush the old timeline before accepting it.
                    player.resetStream();
                    source = packetSource;
                }
                if (header.type() == Protocol.TYPE_HELLO) {
                    lastHelloNanos = System.nanoTime();
                    byte[] ack = Protocol.makePacket(Protocol.TYPE_ACK, header.sequence(), null);
                    send(ack, datagram.getSocketAddress());
                } else if (header.type() == Protocol.TYPE_AUDIO) {
                    if (header.sampleRate() != Protocol.SAMPLE_RATE
                            || header.channels() != Protocol.CHANNELS
                            || header.bits() != Protocol.BITS) {
                        continue;
                    }
                    byte[] pcm = Arrays.copyOfRange(
                            datagram.getData(),
                            header.payloadOffset(),
                            header.payloadOffset() + header.payloadBytes());
                    player.enqueue(header.sequence(), pcm);
                } else if (header.type() == Protocol.TYPE_STOP) {
                    player.resetStream();
                }
            } catch (Exception ex) {
                if (running) {
                    error = ex.getMessage();
                }
            }
        }
    }

    private void send(byte[] packet, SocketAddress address) {
        try {
            synchronized (sendGate) {
                socket.send(new DatagramPacket(packet, packet.length, address));
            }
        } catch (Exception ex) {
            error = ex.getMessage();
        }
    }

    boolean isRunning() {
        return running;
    }

    int port() {
        return port;
    }

    String source() {
        return source;
    }

    String error() {
        return error;
    }

    boolean recentlyContacted() {
        return lastHelloNanos > 0 && System.nanoTime() - lastHelloNanos < 2_000_000_000L;
    }

    @Override
    public void close() {
        running = false;
        if (socket != null) {
            socket.close();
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
