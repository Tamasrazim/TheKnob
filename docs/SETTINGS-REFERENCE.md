# THE KNOB — Settings Reference

All settings are normalized before they reach the steering engine or are saved.

| Setting | Default | Allowed range |
| --- | ---: | ---: |
| Sensitivity | 100% | 10–400% |
| Detents per revolution | 24 | 4–120 |
| Turns from centre to full lock | 1.50 | 0.25–12 turns |
| Maximum steering angle | 540° | 90–1080° |
| Centre return delay | 180 ms | 0–2000 ms |
| Centre return speed | 110% / s | 5–600% / s |
| Deadzone | 2% | 0–20% |
| Keyboard activation threshold | 8% | 1–40% |
| vJoy device ID | 1 | 1–16 |

## Direction keys

- Default Left key: `A`
- Default Right key: `D`
- Both directions must be different, case-insensitively.
- If the same key is entered for both directions, normalization restores the safe defaults `A` and `D`.

## Output mode

- Disabled is the startup default.
- Keyboard sends one digital left/right key at a time.
- vJoy DirectInput sends the continuous normalized axis to an already installed vJoy device.

## Profiles

The default settings file is separate from named profiles. Saving a profile does not change its name into an arbitrary file path. Profile names are sanitized and limited to 48 characters before being used as local file names.
