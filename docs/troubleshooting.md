# Troubleshooting

## Windows says it did not receive a Mac response

1. Confirm the Mac receiver window is open.
2. Confirm the entered IPv4 address matches the Mac window.
3. Confirm both ports are `47832`.
4. Allow incoming connections for Java/SoundBridge in the macOS firewall.
5. Try a phone hotspot with both computers connected to it.

If the hotspot works but campus Wi-Fi does not, the campus network blocks
device-to-device UDP traffic. SoundBridge cannot bypass layer-2 client
isolation.

## Mac app does not open

Run `诊断并启动.command` by right-clicking and choosing Open. It checks:

- macOS version;
- CPU architecture;
- quarantine attributes;
- executable permissions;
- bundled runtime extraction.

The normal launcher writes errors to:

```text
~/Library/Logs/SoundBridgeReceiver.log
```

## No sound but connection is green

- Play audio on the Windows default output device.
- Check the Windows volume mixer.
- Check the Mac receiver volume slider and macOS output volume.
- Confirm the Mac is playing to the expected speaker or headphones.

## Crackles or short gaps

- Move both devices closer to the router.
- Prefer 5 GHz Wi-Fi.
- Stop large downloads during playback.
- Leave the Windows adaptive buffer enabled; it increases automatically after
  underruns.

## Mac says the app cannot be verified

The release is not commercially signed. Right-click the app and choose Open.
If no Open button appears:

```sh
xattr -dr com.apple.quarantine "/path/to/SoundBridge Receiver.app"
open "/path/to/SoundBridge Receiver.app"
```
