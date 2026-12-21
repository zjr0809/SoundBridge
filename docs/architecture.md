# Architecture

## Data path

```text
WASAPI render endpoint
  └─ LoopbackCapture
       └─ RateConverter (48 kHz stereo float)
            └─ PcmRing
                 └─ AudioPacketPump
                      └─ LinkProtocol
                           └─ connected UDP socket
                                └─ ReceiverService
                                     └─ PcmPlayer
                                          └─ SourceDataLine / CoreAudio
```

## Windows sender

### `LoopbackCapture`

Opens the default multimedia render endpoint with
`AudioClientStreamFlags.Loopback`. The capture thread polls the WASAPI capture
client every 3 ms, converts common float/PCM mix formats to stereo float, and
restarts when the default endpoint changes.

### `RateConverter`

Uses NAudio's `WdlResamplingSampleProvider` when the Windows mix format is not
48 kHz. When it is already 48 kHz, samples bypass the resampler.

### `PcmRing`

A lock-protected ring buffer decouples bursty WASAPI delivery from the fixed
UDP send cadence. Its capacity is 100 ms; normal fill is much lower.

### `AudioPacketPump`

- Sends one 240-frame packet every 5 ms.
- Uses absolute `Stopwatch` deadlines instead of sleeping for a fixed duration.
- Starts with a 20 ms target fill.
- Raises the target by 5 ms after an underrun, up to 40 ms.
- Lowers the target by 5 ms after 10 seconds without an underrun, down to 15 ms.
- Drops or repeats at most one sample frame per packet to correct clock drift.

### `DirectAudioLink`

Owns one UDP socket and the audio pipeline. `HELLO` packets are sent every
500 ms; an `ACK` starts or resumes the pipeline. Capture and send failures are
reported to the UI, and capture automatically reopens after a device change.

## macOS receiver

### `ReceiverService`

Binds UDP port 47832, parses packets, answers `HELLO` with `ACK`, and passes
audio to `PcmPlayer`. A changed sender IP/port resets the old sequence state.

### `PcmPlayer`

- Uses a `TreeMap` to reorder packets by sequence.
- Waits for five 5 ms packets before starting playback.
- Tolerates a missing sequence for 14 ms, then skips it.
- Writes PCM to a 40 ms `SourceDataLine` buffer.
- Caps its late packet queue so a network burst cannot create unbounded delay.

### UI

The Swing window reports local IPv4 addresses, source address, packet counts,
packet drops, and audio-output errors. The `.app` launcher extracts the bundled
ARM64 JRE into the user's Library directory and writes startup failures to
`~/Library/Logs/SoundBridgeReceiver.log`.

Closing the window does not terminate audio. On Windows, the `NotifyIcon`
remains in the notification area; on macOS, a `TrayIcon` remains in the menu
bar. Both expose Show and Exit actions.

## Concurrency

The application is a producer-consumer pipeline:

```text
capture producer -> ring -> network consumer
network producer -> jitter buffer -> CoreAudio consumer
```

There is no shared audio buffer touched by both UI and audio threads. UI code
only reads statistics and connection state.
