# THE KNOB — Hardware Compatibility

## What the current version supports

The current build supports a knob that Windows exposes as Volume Up / Volume Down keyboard events.

| Physical behaviour | Current support |
| --- | --- |
| Clockwise turn emits Volume Up | Supported |
| Counter-clockwise turn emits Volume Down | Supported |
| One event per detent | Supported by the low-level hook's key-down guard |
| Separate device selection | Not supported yet |
| Device sends only raw HID reports | Not supported by the current hook |
| Knob uses a vendor-specific report format | Not supported until its report descriptor is inspected |

The Input Monitor is the first diagnostic. Start capture, turn the knob in both directions, and confirm that each detent creates one event with the expected direction.

## Compatibility check

Before changing code for a particular keyboard:

1. Connect the keyboard and open Device Manager.
2. Confirm the physical device is present and note its product/manufacturer name.
3. Run THE KNOB and open Input Monitor.
4. Start Capture and rotate the knob clockwise and counter-clockwise.
5. Check whether the input monitor reports Volume Up and Volume Down.
6. Check whether Windows volume is suppressed during capture.
7. Connect a second keyboard or media control and verify the current global-hook limitation is understood.

Do not assume a volume knob is always exposed as ordinary keyboard input. Some devices expose a separate HID Consumer Control top-level collection, while others may use a vendor-defined collection or custom report format.

## Device-specific support direction

The intended next step is a Raw Input device layer that can enumerate HID top-level collections, display physical device names, and filter input by the selected device handle.

For standard Consumer Control devices, the USB HID Usage Tables define:
- Consumer Control: Usage Page `0x0C`, Usage `0x01`;
- Volume Increment: Consumer Usage `0xE9`;
- Volume Decrement: Consumer Usage `0xEA`.

These usage IDs are not sufficient to decode every device. A correct implementation must inspect the device's preparsed data and report descriptor through Windows HID APIs. It must not assume that a byte position or bit mask is common to every keyboard.

## Acceptance requirements for device selection

- Show connected eligible devices with a readable name and VID/PID where available.
- Let the user choose exactly one steering device.
- Ignore matching volume reports from unselected devices.
- Show raw input metadata and decoded detent direction in the Input Monitor.
- Handle device removal and reconnection without crashing.
- Remove Raw Input registrations and native resources on Stop Capture and app shutdown.
- Keep the current Volume Up/Down hook available as an explicitly labelled fallback mode until the Raw Input implementation is verified on real hardware.
