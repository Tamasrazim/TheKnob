# THE KNOB — QA Test Plan

## Core steering tests

- [ ] One complete configured number of detents reaches right lock.
- [ ] The same number in the opposite direction reaches left lock.
- [ ] Counter-rotation moves the current position back toward centre.
- [ ] Sensitivity changes the effective number of detents to lock.
- [ ] Position never exceeds -1 or +1.
- [ ] Maximum angle changes the displayed angle but not the normalized axis.
- [ ] Deadzone returns zero near centre and rescales the remaining range.
- [ ] Precision and Aggressive curves behave on opposite sides of Linear.
- [ ] Hybrid waits for the delay, then returns.
- [ ] Spring begins returning immediately.
- [ ] Manual keeps its position.
- [ ] Return movement does not overshoot centre.
- [ ] Centre Steering resets position and clears direction indication.

## UI and persistence tests

- [ ] The turns-to-lock readout shows the effective detent count for current sensitivity.
- [ ] Left and Right key changes update the active settings while the user types.
- [ ] Left and Right keys cannot be configured to the same value.
- [ ] vJoy device ID changes update the active settings.
- [ ] Save Settings writes a complete settings file.
- [ ] Save Profile writes a named profile.
- [ ] Load Profile restores every setting and refreshes the UI.
- [ ] Corrupt settings fall back to defaults and write a diagnostic entry.
- [ ] Failed writes show a visible error instead of crashing the window.

## Capture and output safety

- [ ] Capture starts only after explicit user action.
- [ ] Capture stops and removes the Windows hook.
- [ ] Keyboard mode holds only one direction at a time.
- [ ] Returning to centre releases the held key.
- [ ] Stop Capture releases keys and relinquishes vJoy.
- [ ] Closing the app releases keys and relinquishes vJoy.
- [ ] Disabled output sends no game input.
- [ ] vJoy missing, busy, or unavailable produces a visible error.

## Hardware compatibility

- [ ] Confirm the knob emits Volume Up / Volume Down keyboard events.
- [ ] Confirm Windows volume does not change while capture is enabled.
- [ ] Confirm a second keyboard's volume keys are also intercepted by the present global hook.
- [ ] Do not mark device-specific input as passed until Raw Input identifies the selected physical device.
