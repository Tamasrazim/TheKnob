# THE KNOB

A Windows rotary-steering utility. It turns a keyboard volume knob into a bounded virtual steering axis.

## Current build

- Clockwise volume-key detents steer right; counter-clockwise detents steer left.
- Configurable sensitivity, detents per revolution, turns from centre to full lock, maximum steering angle, deadzone and response curve, with a live effective-detent readout.
- Hybrid, spring and manual centering modes.
- Live steering dial and event monitor.
- Keyboard output (left/right keys) and optional vJoy DirectInput X-axis output.
- Local JSON settings and named profiles, with atomic file replacement and visible save failures.
- One-revolution calibration helper.

## Project docs

- [Product specification](docs/PRODUCT-SPEC.md)
- [Steering math and tuning](docs/STEERING-MATH.md)
- [Input bridge and hardware roadmap](docs/INPUT-BRIDGE.md)
- [Hardware compatibility](docs/HARDWARE-COMPATIBILITY.md)
- [Settings reference](docs/SETTINGS-REFERENCE.md)
- [Build and diagnostics](docs/RELEASE-AND-SETUP.md)
- [QA test plan](docs/QA-TEST-PLAN.md)

## Important input limitation

This first build listens for the Windows low-level keyboard events VK_VOLUME_UP and VK_VOLUME_DOWN using WH_KEYBOARD_LL. It does not yet parse raw HID Consumer Control reports or identify which physical device sent a volume event. While capture is enabled, it suppresses standard Volume Up/Down keyboard events system-wide so Windows volume does not change. Other volume keys/remotes may therefore be intercepted too.

If your knob does not produce those keyboard events, the next engineering step is device-specific Raw Input/HID Consumer Control support. The Input Monitor helps verify the current event path.

## Outputs

- Disabled is the safe default. The dial and engine work without sending game input.
- Keyboard holds the configured left or right key while the steering axis is beyond the activation threshold. It releases the key on centre, capture stop and app shutdown.
- vJoy DirectInput sends the axis to a separately installed vJoy device. This is DirectInput, not an Xbox/XInput controller. The app does not bundle or install a virtual-device driver.

vJoy is optional and has to be installed separately. Its driver is old; use it only if you already trust and need it. ViGEmBus is not used.

## Build

Requirements: Windows 10/11 and the .NET 10 SDK.

Open TheKnob.sln in Visual Studio 2026 or build from PowerShell:

    dotnet restore TheKnob.sln
    dotnet build TheKnob.sln -c Release
    dotnet run --project tests/TheKnob.Core.Specs -c Release

The app is WPF and Windows-only. GitHub Actions builds it on a Windows runner and publishes a self-contained win-x64 artifact.

## First run

1. Start the app. Output mode is Disabled.
2. Open Input Monitor and press Start Capture.
3. Rotate the keyboard knob both ways. Confirm Volume Up/Down events appear and the dial moves.
4. If movement is reversed, enable Invert Direction.
5. Calibrate by starting calibration, turning the knob exactly one full revolution, then finishing calibration.
6. Tune Sensitivity and Turns to Full Lock in Steering Lab.
7. Test keyboard output in a harmless text editor first. Then select Keyboard and configure keys.
8. Stop capture to remove the global hook and release outputs.

Some games running elevated may require The Knob to run at the same integrity level (for example, as administrator) before simulated keyboard input is accepted.

## Steering model

The knob has no physical centre. The app therefore keeps a separate virtual steering position. Physical knob rotation can continue indefinitely; the virtual steering value is clamped from -1 to +1. Hybrid centering waits for the configured idle delay, then returns the virtual value to zero at the selected speed. Counter-rotation changes the value immediately and can oppose the return spring.

## Safety

Capture is off by default. Stop Capture immediately releases simulated keys and relinquishes vJoy. Do not use the app as a safety-critical control system.
