# Input Bridge

## Current implementation

`LowLevelKeyboardHook` installs a Windows `WH_KEYBOARD_LL` hook while Start Capture is active.

It listens for:
- `VK_VOLUME_UP` → one clockwise / right detent;
- `VK_VOLUME_DOWN` → one counter-clockwise / left detent.

Repeated key-down events are ignored until the corresponding key-up event arrives, so holding a volume key does not create a stream of detents.

Injected events are ignored to reduce feedback from software-generated key input.

## Global interception warning

The hook does not receive a reliable physical-device identity. If another keyboard, media key, remote, or application generates the same volume events while capture is active, the hook can intercept those too.

This implementation intentionally suppresses recognized Volume Up / Volume Down events while capture is running. Windows volume may not change while the hook is active.

Capture is disabled by default and the hook is removed when capture stops or the app closes.

## Device-specific input milestone

The next hardware-specific input path should use Windows Raw Input and HID Consumer Control reports rather than relying only on global volume-key events.

Design requirements:
1. Enumerate attached HID-capable devices and show their manufacturer/product labels where available.
2. Register for the relevant Consumer Control input collection.
3. Track the originating device handle for each raw input packet.
4. Let the user select one device as the steering knob.
5. Decode only the selected device's supported clockwise and counter-clockwise controls.
6. Preserve the current `SteeringEngine.ApplyDetent(direction)` contract so the steering math remains independent from the hardware transport.
7. Keep the low-level volume-key hook as a compatibility fallback, not as the preferred device-specific mode.

Do not assume every keyboard knob reports the same HID usage or event format. The Input Monitor should display the selected device, raw report metadata, decoded direction, and ignored-event reason before the Raw Input mode is considered ready.

## Input acceptance tests

- One physical detent produces exactly one steering event.
- A held volume key does not repeat as multiple detents.
- Key-up clears the repeat guard.
- Injected events are ignored.
- Clockwise and counter-clockwise directions are consistent.
- Stopping capture removes the hook.
- Device-specific mode ignores events from every unselected device.


## Windows and HID references

- [Raw Input overview — Microsoft Learn](https://learn.microsoft.com/windows/win32/inputdev/about-raw-input)
- [Using Raw Input — Microsoft Learn](https://learn.microsoft.com/windows/win32/inputdev/using-raw-input)
- [RAWINPUTDEVICE and registration flags — Microsoft Learn](https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-rawinputdevice)
- [GetRawInputData — Microsoft Learn](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getrawinputdata)
- [USB HID Usage Tables — USB-IF](https://www.usb.org/sites/default/files/hut1_12.pdf)

The HID Consumer page is Usage Page `0x0C`; Consumer Control is Usage `0x01`. Volume Increment and Volume Decrement appear as Consumer usages `0xE9` and `0xEA` respectively. These values describe the standard usages, but a keyboard's actual top-level collection and report layout still need to be inspected before parsing reports.
