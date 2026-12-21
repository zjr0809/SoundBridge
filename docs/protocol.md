# SoundBridge UDP protocol v1

All multi-byte integer fields use big-endian order. Audio payload samples are
little-endian signed 16-bit PCM.

## Header

The header is 40 bytes.

| Offset | Size | Field |
|---:|---:|---|
| 0 | 4 | Magic `SNDB` (`0x534E4442`) |
| 4 | 1 | Protocol version (`1`) |
| 5 | 1 | Packet type |
| 6 | 2 | Header length (`40`) |
| 8 | 8 | Packet sequence |
| 16 | 8 | Sender timestamp |
| 24 | 4 | Sample rate (`48000`) |
| 28 | 2 | Channels (`2`) |
| 30 | 2 | Bits per sample (`16`) |
| 32 | 4 | Payload length |
| 36 | 4 | Reserved |

## Packet types

| Value | Name | Payload | Meaning |
|---:|---|---|---|
| 1 | `HELLO` | empty | Discovery/liveness probe |
| 2 | `ACK` | empty | Receiver accepts the sender |
| 3 | `AUDIO` | PCM | 5 ms stereo audio |
| 4 | `STOP` | empty | Flush current playback timeline |

The sender transmits `HELLO` every 500 ms and expects the receiver to echo its
sequence in `ACK`.

## Audio packet

```text
240 frames × 2 channels × 2 bytes = 960 bytes
960-byte payload + 40-byte header + 28-byte UDP/IPv4 header = 1,028 bytes
```

A packet is below the common 1500-byte Ethernet MTU, so it is not normally
split by IP fragmentation.

The packet rate is 200 packets/s and the raw audio rate is:

```text
48000 × 2 × 16 = 1,536,000 bit/s
```

## Sequence handling

The sender increments the sequence for every audio packet. The receiver:

1. Inserts packets into an ordered map.
2. Plays the expected sequence when available.
3. Waits up to 14 ms for a missing packet.
4. Skips to the next available packet if the gap remains.
5. Flushes all state when the sender source address changes or `STOP` arrives.

Audio does not use retransmission. Waiting for a missing packet would delay all
later audio and is unsuitable for a real-time stream.
