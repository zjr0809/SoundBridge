# Privacy

SoundBridge is a LAN-only audio sender.

## Data collected

The sender reads PCM samples from the current Windows default playback device.
It sends those samples as UDP packets to the IPv4 address entered by the user.

The receiver stores only:

- The temporary five-packet audio jitter buffer.
- In-memory counters shown in the window.
- An optional startup log under `~/Library/Logs/SoundBridgeReceiver.log`.

## Data not collected

- No audio is uploaded to the internet.
- No telemetry, analytics, crash-reporting SDK, advertising, or account system
  is included.
- No microphone is opened.
- No passwords, API keys, OAuth tokens, or GitHub credentials are requested.
- No source-code build embeds a developer username, local workspace path, or
  personal network address.

## Local files

Windows settings are stored at:

```text
%APPDATA%\SoundBridge\sender-settings.json
```

macOS extracts its bundled runtime and keeps the startup log at:

```text
~/Library/Application Support/SoundBridgeReceiver
~/Library/Logs/SoundBridgeReceiver.log
```

## Security limitation

Protocol v1 is not encrypted or authenticated. It is designed for a trusted
local network. A malicious device on the same network that knows the protocol
could send audio packets to the receiver. Do not expose UDP port 47832 to the
internet.
