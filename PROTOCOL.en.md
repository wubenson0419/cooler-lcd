[繁體中文](PROTOCOL.md) | **English**

# Protocol

Device: USB HID, `VID 0x0B05`, `PID 0x1C7B`. Worked out by observation; this is not official documentation. Lengths exclude the leading report ID (0).

## Control interface (440 bytes)

| Offset | Value | Meaning |
|---|---|---|
| 0 | `0x12` | |
| 1 | `0x01` | |
| 3 | `0x80` | |
| 4 | 0–100 | Panel brightness |

Sent once on connect.

## Image interface (1024 bytes per packet)

A frame is a 320×320 baseline JPEG split into chunks of up to 1020 bytes.

| Offset | First packet | Following packets |
|---|---|---|
| 0 | `0x08` | `0x08` |
| 1 | packet count | packet index (starting at 1) |
| 3 | `0x80` | `0x00` |
| 4–1023 | JPEG data | JPEG data |

## Notes

- The format allows at most 39 packets. The vendor app uses about 10 KB per frame; large and fast frames can turn the screen black.
- Without data for about 3 seconds the panel returns to its built-in animation.
