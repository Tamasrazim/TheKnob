# THE KNOB — Product Specification

Status: current implementation contract, 2026-12-06.

## Purpose

THE KNOB converts a keyboard rotary volume control into a virtual left/right steering wheel. The physical knob may rotate continuously and has no mechanical centre. The application therefore keeps its own bounded virtual steering position.

The first release is a Windows desktop utility. It does not control throttle, brake, clutch, gear changes, or any other axis.

## Core interaction

- Clockwise detents move steering right.
- Counter-clockwise detents move steering left.
- Direction can be inverted in settings.
- The virtual steering position is clamped to the range `-1.0..+1.0`.
- Full left is `-1.0`; centre is `0.0`; full right is `+1.0`.
- The centre is software-defined. It is not inferred from the physical knob's rotational angle.

## Controls

| Setting | Meaning |
| --- | --- |
| Sensitivity | Multiplier applied to every received detent |
| Detents per revolution | Measured number of input events in one full physical rotation |
| Turns from centre to full lock | How many physical knob revolutions reach the steering limit |
| Maximum steering angle | Displayed wheel-angle limit at full virtual lock |
| Deadzone | Small output range around centre that is sent as zero |
| Response curve | Linear, Precision, or Aggressive shaping of the output axis |
| Return behaviour | Hybrid, Spring, or Manual |
| Return delay | Idle time before Hybrid return begins |
| Return speed | How quickly the virtual steering position moves toward centre |
| Invert direction | Swaps clockwise/right and counter-clockwise/left |
| Left / Right key | Keyboard output selected for each direction |
| Keyboard activation threshold | Minimum normalized axis required before a key is held |

## Centering behaviour

- **Hybrid:** after the knob becomes idle for the selected delay, the virtual steering position returns toward zero.
- **Spring:** return begins immediately after the latest knob detent.
- **Manual:** the position stays where it was until the user counter-rotates or presses Centre Steering.

The return is a software spring. It changes the virtual steering value; it does not physically turn the knob.

## Output modes

- **Disabled:** default safe mode. The dashboard and steering engine still work, but no game input is sent.
- **Keyboard:** sends only the configured left or right key. It holds at most one of those keys at a time and releases both directions when centred or capture stops.
- **vJoy DirectInput:** sends a normalized steering X-axis to an already installed vJoy device. vJoy is optional and not bundled.

## Input limitation

The current input bridge listens for Windows low-level Volume Up and Volume Down keyboard events. It cannot identify which physical keyboard produced an event. While capture is enabled, matching volume events from other devices can also be intercepted.

Device-specific Raw Input / HID Consumer Control support is a separate future milestone. Do not describe the current hook as device-specific.

## Safety defaults

- Capture is off when the application starts.
- Output mode starts as Disabled.
- The application releases held simulated keys and relinquishes vJoy when capture stops or the window closes.
- Never describe THE KNOB as a safety-critical controller.
