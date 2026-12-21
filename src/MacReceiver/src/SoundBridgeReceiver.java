import java.awt.BorderLayout;
import java.awt.AWTException;
import java.awt.BasicStroke;
import java.awt.Color;
import java.awt.Cursor;
import java.awt.Dimension;
import java.awt.Font;
import java.awt.Graphics2D;
import java.awt.GridBagConstraints;
import java.awt.GridBagLayout;
import java.awt.Image;
import java.awt.Insets;
import java.awt.MenuItem;
import java.awt.PopupMenu;
import java.awt.RenderingHints;
import java.awt.SystemTray;
import java.awt.TrayIcon;
import java.awt.event.WindowAdapter;
import java.awt.event.WindowEvent;
import java.awt.image.BufferedImage;
import java.io.InputStream;
import java.net.Inet4Address;
import java.net.InetAddress;
import java.net.NetworkInterface;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import javax.imageio.ImageIO;
import javax.swing.BorderFactory;
import javax.swing.Box;
import javax.swing.BoxLayout;
import javax.swing.JButton;
import javax.swing.JFrame;
import javax.swing.JLabel;
import javax.swing.JPanel;
import javax.swing.JSlider;
import javax.swing.SwingConstants;
import javax.swing.SwingUtilities;
import javax.swing.Timer;
import javax.swing.UIManager;
import javax.swing.WindowConstants;

public final class SoundBridgeReceiver extends JFrame implements AutoCloseable {
    private static final Color NAVY = new Color(15, 31, 48);
    private static final Color GREEN = new Color(20, 145, 105);
    private static final Color SLATE = new Color(77, 92, 110);
    private static final Color BACKGROUND = new Color(244, 247, 250);
    private static final Font UI_FONT = new Font("SansSerif", Font.PLAIN, 13);

    private final PcmPlayer player;
    private ReceiverService service;
    private final JLabel statusTitle = new JLabel("正在等待 Windows");
    private final JLabel statusDetail = new JLabel("请启动 Windows 发送端并输入本机地址");
    private final JLabel sourceLabel = new JLabel("尚未连接");
    private final JLabel statsLabel = new JLabel("收包 0 · 播放 0 · 丢包 0");
    private final JLabel dot = new JLabel("●");
    private final JButton toggleButton = new JButton("停止接收");
    private final JPanel addressesPanel = new JPanel();
    private final Timer uiTimer;
    private final int port;
    private volatile String startupError = "";
    private SystemTray systemTray;
    private TrayIcon trayIcon;
    private boolean trayHintShown;

    SoundBridgeReceiver(int port, boolean playbackEnabled) {
        super("SoundBridge Receiver");
        this.port = port;
        this.player = new PcmPlayer(playbackEnabled);
        try {
            UIManager.setLookAndFeel(UIManager.getSystemLookAndFeelClassName());
        } catch (Exception ignored) {
        }
        setDefaultCloseOperation(WindowConstants.DO_NOTHING_ON_CLOSE);
        setMinimumSize(new Dimension(620, 520));
        setSize(660, 560);
        setLocationRelativeTo(null);
        buildUi();
        installTray();
        addWindowListener(new WindowAdapter() {
            @Override
            public void windowClosing(WindowEvent event) {
                hideToBackground();
            }
        });
        startReceiver();
        player.start();
        uiTimer = new Timer(250, ignored -> refreshUi());
        uiTimer.start();
    }

    private void installTray() {
        if (!SystemTray.isSupported()) {
            return;
        }
        PopupMenu menu = new PopupMenu();
        MenuItem show = new MenuItem("显示 SoundBridge Receiver");
        show.addActionListener(event -> showFromBackground());
        MenuItem exit = new MenuItem("退出（停止音频）");
        exit.addActionListener(event -> exitApplication());
        menu.add(show);
        menu.addSeparator();
        menu.add(exit);

        trayIcon = new TrayIcon(loadTrayImage(), "SoundBridge Receiver", menu);
        trayIcon.setImageAutoSize(true);
        trayIcon.addActionListener(event -> showFromBackground());
        systemTray = SystemTray.getSystemTray();
        try {
            systemTray.add(trayIcon);
        } catch (AWTException error) {
            systemTray = null;
            trayIcon = null;
        }
    }

    private Image loadTrayImage() {
        try (InputStream input = getClass().getResourceAsStream("/soundbridge-tray.png")) {
            if (input != null) {
                Image image = ImageIO.read(input);
                if (image != null) {
                    return image;
                }
            }
        } catch (Exception ignored) {
        }
        return createFallbackTrayImage();
    }

    private static Image createFallbackTrayImage() {
        BufferedImage image = new BufferedImage(32, 32, BufferedImage.TYPE_INT_ARGB);
        Graphics2D graphics = image.createGraphics();
        graphics.setRenderingHint(RenderingHints.KEY_ANTIALIASING, RenderingHints.VALUE_ANTIALIAS_ON);
        graphics.setColor(new Color(13, 49, 71));
        graphics.fillRoundRect(1, 1, 30, 30, 9, 9);
        graphics.setColor(new Color(56, 241, 208));
        graphics.setStroke(new BasicStroke(2.6f, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND));
        graphics.drawArc(6, 6, 20, 18, 205, 130);
        graphics.setColor(Color.WHITE);
        graphics.fillOval(4, 12, 8, 8);
        graphics.fillOval(20, 12, 8, 8);
        graphics.dispose();
        return image;
    }

    private void hideToBackground() {
        if (trayIcon != null) {
            setVisible(false);
            if (!trayHintShown) {
                trayHintShown = true;
                trayIcon.displayMessage(
                        "SoundBridge 仍在后台运行",
                        "接收和播放不会停止。点击菜单栏图标可恢复窗口，菜单里可选择彻底退出。",
                        TrayIcon.MessageType.INFO);
            }
            return;
        }
        // If a desktop does not expose SystemTray, keep the process alive by
        // minimizing instead of terminating playback.
        setExtendedState(JFrame.ICONIFIED);
    }

    private void showFromBackground() {
        setVisible(true);
        setExtendedState(JFrame.NORMAL);
        toFront();
        requestFocus();
    }

    private void exitApplication() {
        close();
        dispose();
        System.exit(0);
    }

    private void buildUi() {
        JPanel root = new JPanel(new BorderLayout());
        root.setBackground(BACKGROUND);
        setContentPane(root);

        JPanel header = new JPanel(null);
        header.setBackground(NAVY);
        header.setPreferredSize(new Dimension(660, 104));
        JLabel title = new JLabel("SoundBridge Receiver");
        title.setForeground(Color.WHITE);
        title.setFont(new Font("SansSerif", Font.BOLD, 24));
        title.setBounds(28, 20, 500, 36);
        header.add(title);
        JLabel subtitle = new JLabel("Windows 声音 · 局域网直连 · 48 kHz 无损立体声");
        subtitle.setForeground(new Color(185, 201, 216));
        subtitle.setFont(new Font("SansSerif", Font.PLAIN, 13));
        subtitle.setBounds(30, 63, 520, 22);
        header.add(subtitle);
        root.add(header, BorderLayout.NORTH);

        JPanel content = new JPanel();
        content.setOpaque(false);
        content.setBorder(BorderFactory.createEmptyBorder(20, 26, 20, 26));
        content.setLayout(new BoxLayout(content, BoxLayout.Y_AXIS));
        root.add(content, BorderLayout.CENTER);

        content.add(card(titlePanel()));
        content.add(Box.createVerticalStrut(14));
        content.add(card(addressCard()));
        content.add(Box.createVerticalStrut(14));
        content.add(card(controlCard()));
    }

    private JPanel titlePanel() {
        JPanel panel = new JPanel(new GridBagLayout());
        panel.setOpaque(false);
        GridBagConstraints c = new GridBagConstraints();
        c.gridx = 0;
        c.gridy = 0;
        c.anchor = GridBagConstraints.NORTHWEST;
        dot.setForeground(new Color(150, 159, 170));
        dot.setFont(new Font("SansSerif", Font.BOLD, 22));
        panel.add(dot, c);
        c.gridx = 1;
        c.insets = new Insets(0, 8, 0, 0);
        statusTitle.setFont(new Font("SansSerif", Font.BOLD, 18));
        statusTitle.setForeground(NAVY);
        panel.add(statusTitle, c);
        c.gridx = 1;
        c.gridy = 1;
        c.weightx = 1;
        c.fill = GridBagConstraints.HORIZONTAL;
        c.insets = new Insets(3, 8, 0, 0);
        statusDetail.setForeground(SLATE);
        panel.add(statusDetail, c);
        return panel;
    }

    private JPanel addressCard() {
        JPanel panel = new JPanel();
        panel.setOpaque(false);
        panel.setLayout(new BoxLayout(panel, BoxLayout.Y_AXIS));
        JLabel title = sectionTitle("在 Windows 发送端输入这个地址");
        panel.add(title);
        panel.add(Box.createVerticalStrut(8));
        addressesPanel.setOpaque(false);
        addressesPanel.setLayout(new BoxLayout(addressesPanel, BoxLayout.Y_AXIS));
        fillAddresses();
        panel.add(addressesPanel);
        panel.add(Box.createVerticalStrut(7));
        JLabel portLabel = new JLabel("端口：" + port + "  ·  格式：48 kHz / 16-bit / Stereo");
        portLabel.setForeground(new Color(115, 127, 140));
        portLabel.setFont(new Font("SansSerif", Font.PLAIN, 12));
        panel.add(portLabel);
        return panel;
    }

    private JPanel controlCard() {
        JPanel panel = new JPanel(new GridBagLayout());
        panel.setOpaque(false);
        GridBagConstraints c = new GridBagConstraints();
        c.gridx = 0;
        c.gridy = 0;
        c.gridwidth = 2;
        c.weightx = 1;
        c.fill = GridBagConstraints.HORIZONTAL;
        sourceLabel.setForeground(SLATE);
        panel.add(sourceLabel, c);

        c.gridy = 1;
        c.insets = new Insets(5, 0, 12, 0);
        statsLabel.setForeground(new Color(115, 127, 140));
        panel.add(statsLabel, c);

        c.gridy = 2;
        c.gridwidth = 1;
        c.weightx = 0;
        c.fill = GridBagConstraints.NONE;
        c.insets = new Insets(0, 0, 0, 14);
        JLabel volumeLabel = new JLabel("电脑音量");
        volumeLabel.setForeground(SLATE);
        panel.add(volumeLabel, c);

        c.gridx = 1;
        c.weightx = 1;
        c.fill = GridBagConstraints.HORIZONTAL;
        JSlider volume = new JSlider(-24, 6, 0);
        volume.setOpaque(false);
        volume.setMajorTickSpacing(6);
        volume.setPaintTicks(true);
        volume.addChangeListener(e -> player.setGainDb(volume.getValue()));
        panel.add(volume, c);

        toggleButton.setCursor(Cursor.getPredefinedCursor(Cursor.HAND_CURSOR));
        toggleButton.setFocusPainted(false);
        toggleButton.setBackground(new Color(89, 103, 118));
        toggleButton.setForeground(Color.WHITE);
        toggleButton.setFont(new Font("SansSerif", Font.BOLD, 13));
        toggleButton.addActionListener(e -> toggleReceiver());

        c.gridx = 0;
        c.gridy = 3;
        c.gridwidth = 2;
        c.weightx = 1;
        c.fill = GridBagConstraints.HORIZONTAL;
        c.insets = new Insets(14, 0, 0, 0);
        panel.add(toggleButton, c);
        return panel;
    }

    private static JPanel card(JPanel content) {
        JPanel panel = new JPanel(new BorderLayout());
        panel.setBackground(Color.WHITE);
        panel.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(new Color(218, 225, 233)),
                BorderFactory.createEmptyBorder(16, 18, 16, 18)));
        panel.add(content, BorderLayout.CENTER);
        return panel;
    }

    private static JLabel sectionTitle(String text) {
        JLabel label = new JLabel(text);
        label.setForeground(NAVY);
        label.setFont(new Font("SansSerif", Font.BOLD, 15));
        return label;
    }

    private void fillAddresses() {
        addressesPanel.removeAll();
        List<String> addresses = localAddresses();
        if (addresses.isEmpty()) {
            JLabel none = new JLabel("没有找到局域网 IPv4 地址，请检查 Wi-Fi");
            none.setForeground(new Color(190, 65, 55));
            addressesPanel.add(none);
        } else {
            for (String address : addresses) {
                JLabel label = new JLabel(address);
                label.setForeground(NAVY);
                label.setFont(new Font("Monospaced", Font.BOLD, 20));
                addressesPanel.add(label);
            }
        }
        addressesPanel.revalidate();
        addressesPanel.repaint();
    }

    private static List<String> localAddresses() {
        List<String> addresses = new ArrayList<>();
        try {
            for (NetworkInterface network : Collections.list(NetworkInterface.getNetworkInterfaces())) {
                if (!network.isUp() || network.isLoopback() || network.isVirtual()) {
                    continue;
                }
                for (InetAddress address : Collections.list(network.getInetAddresses())) {
                    if (address instanceof Inet4Address
                            && !address.isLoopbackAddress()
                            && !address.isLinkLocalAddress()
                            && !address.isMulticastAddress()) {
                        addresses.add(address.getHostAddress());
                    }
                }
            }
        } catch (Exception ignored) {
        }
        addresses.sort(String::compareTo);
        return addresses;
    }

    private void startReceiver() {
        try {
            if (service != null) {
                service.close();
            }
            service = new ReceiverService(port, player);
            service.start();
            startupError = "";
            toggleButton.setText("停止接收");
            toggleButton.setBackground(new Color(89, 103, 118));
        } catch (Exception ex) {
            startupError = ex.getMessage();
            toggleButton.setText("重新启动接收");
            toggleButton.setBackground(GREEN);
        }
    }

    private void toggleReceiver() {
        if (service != null && service.isRunning()) {
            service.close();
            toggleButton.setText("开始接收");
            toggleButton.setBackground(GREEN);
        } else {
            startReceiver();
        }
    }

    private void refreshUi() {
        if (service == null || !service.isRunning()) {
            dot.setForeground(new Color(207, 91, 78));
            statusTitle.setText(startupError.isBlank() ? "接收已停止" : "无法启动接收");
            statusDetail.setText(startupError.isBlank()
                    ? "点击下方按钮重新开始"
                    : startupError + "（端口可能已被占用）");
            return;
        }
        if (!player.error().isBlank()) {
            dot.setForeground(new Color(207, 91, 78));
            statusTitle.setText("Mac 音频输出失败");
            statusDetail.setText(player.error());
            return;
        }
        if (player.playing()) {
            dot.setForeground(GREEN);
            statusTitle.setText("正在播放 Windows 声音");
            statusDetail.setText("低延迟直连已建立");
        } else {
            dot.setForeground(service.recentlyContacted()
                    ? new Color(224, 154, 39)
                    : new Color(150, 159, 170));
            statusTitle.setText(service.recentlyContacted() ? "已连接，等待声音" : "正在等待 Windows");
            statusDetail.setText(service.recentlyContacted()
                    ? "连接正常，在电脑上播放任意声音"
                    : "请启动 Windows 发送端并输入上方地址");
        }
        sourceLabel.setText(service.source().isBlank()
                ? "尚未连接"
                : "Windows 来源：" + service.source());
        statsLabel.setText("收包 " + player.received()
                + " · 播放 " + player.played()
                + " · 丢包 " + player.dropped());
        if (!service.error().isBlank()) {
            statusDetail.setText("网络错误：" + service.error());
        }
    }

    @Override
    public void close() {
        uiTimer.stop();
        if (service != null) {
            service.close();
        }
        player.close();
        if (systemTray != null && trayIcon != null) {
            systemTray.remove(trayIcon);
        }
        trayIcon = null;
        systemTray = null;
    }

    public static void main(String[] args) throws Exception {
        int port = Protocol.DEFAULT_PORT;
        int seconds = 0;
        boolean noAudio = false;
        for (int i = 0; i < args.length; i++) {
            if ("--port".equals(args[i]) && i + 1 < args.length) {
                port = Integer.parseInt(args[++i]);
            } else if ("--seconds".equals(args[i]) && i + 1 < args.length) {
                seconds = Integer.parseInt(args[++i]);
            } else if ("--no-audio".equals(args[i])) {
                noAudio = true;
            }
        }

        if (seconds > 0) {
            PcmPlayer headlessPlayer = new PcmPlayer(!noAudio);
            ReceiverService headlessService = new ReceiverService(port, headlessPlayer);
            headlessPlayer.start();
            headlessService.start();
            System.out.println("READY " + port);
            Thread.sleep(seconds * 1000L);
            System.out.println("RECEIVED " + headlessPlayer.received()
                    + " PLAYED " + headlessPlayer.played()
                    + " DROPPED " + headlessPlayer.dropped());
            headlessService.close();
            headlessPlayer.close();
            return;
        }

        int uiPort = port;
        SwingUtilities.invokeLater(() -> {
            SoundBridgeReceiver window = new SoundBridgeReceiver(uiPort, true);
            window.setVisible(true);
        });
    }
}
