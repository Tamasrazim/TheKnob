# Steering Model and Tuning Math

This document describes the values produced by `TheKnob.Core.SteeringEngine`.

## State

The engine stores one normalized virtual steering position:

```text
position ∈ [-1, +1]
left lock = -1
centre    =  0
right lock= +1
```

The physical knob can rotate without a hard stop. Every received detent changes the virtual position, and the result is clamped.

## Detents to full lock

Let:

- `D` = measured detents per physical revolution;
- `T` = knob turns from centre to full lock;
- `S` = sensitivity percentage divided by 100;
- `direction` = -1 for counter-clockwise, +1 for clockwise (before optional inversion).

The base detents to full lock are:

```text
N = D × T
```

Each detent applies:

```text
step = S / N
position = clamp(position + direction × step, -1, +1)
```

The approximate number of received detents to reach lock from centre is:

```text
effective detents = ceil(N / S)
```

Examples with 24 detents/revolution and 1.5 turns to lock:

| Sensitivity | Approx. detents to full lock |
| ---: | ---: |
| 50% | 72 |
| 100% | 36 |
| 200% | 18 |

Sensitivity changes how much each detent moves the virtual wheel. The turns setting establishes the base physical rotation range.

## Steering angle

The dashboard's displayed wheel angle is:

```text
angleDegrees = position × maximumSteeringAngleDegrees
```

For a 540° setting, full left displays -540°, centre 0°, and full right +540°.

The game-facing axis remains normalized to -1..+1. The angle setting does not change the range of the axis.

## Deadzone and response curve

The engine first shapes the magnitude using an exponent:

| Curve | Exponent | Effect |
| --- | ---: | --- |
| Linear | 1.00 | Direct response |
| Precision | 1.65 | Finer movement near centre |
| Aggressive | 0.72 | Faster response near centre |

Then it applies the deadzone `z`:

```text
if abs(shaped) <= z:
    output = 0
else:
    output = sign(shaped) × (abs(shaped) - z) / (1 - z)
```

This makes the remaining range fill the complete normalized output range instead of reducing maximum output.

## Return spring

The timer supplies elapsed time `dt` in seconds. The current implementation limits one tick's `dt` to 50 ms so a delayed UI tick cannot cause a large jump.

```text
returnAmount = (returnSpeedPercentPerSecond / 100) × dt
position = moveToward(position, 0, returnAmount)
```

- Spring begins after each detent.
- Hybrid begins after the configured input-idle delay.
- Manual never auto-returns.

Counter-rotation still changes position immediately. It can oppose the spring by applying detents in the other direction.

## Keyboard output

Keyboard mode does not emulate a continuous axis. It maps the normalized output to two digital directions:

```text
output <= -threshold  → hold Left key
output >= +threshold  → hold Right key
otherwise             → release both
```

Only one steering key may be active at a time. vJoy is the continuous-axis option.
