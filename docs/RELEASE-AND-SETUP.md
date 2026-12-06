# THE KNOB — Build, First Run, and Diagnostics

## Development build

Requirements: Windows 10/11, .NET 10 SDK, and the repository's Windows-targeting build prerequisites.

From the repository root:

```powershell
dotnet restore TheKnob.sln
dotnet build TheKnob.sln -c Release --no-restore
dotnet run --project tests/TheKnob.Core.Specs -c Release
dotnet run --project src/TheKnob.App -c Release
```

The WPF application is Windows-only. The core steering engine and its console specification runner are independent of WPF.

## GitHub Actions release artifact

The `Build The Knob` workflow builds the solution, runs the steering engine specifications, and publishes a self-contained `win-x64` build. Download the `TheKnob-win-x64` artifact from the successful workflow run.

The app does not bundle vJoy. Select vJoy DirectInput only when a compatible vJoy installation and device are already present.

## First run

1. Open THE KNOB. Capture should be off and Output should be Disabled.
2. Open Input Monitor and start capture.
3. Turn the knob both ways and verify the event direction.
4. Tune sensitivity and turns from centre to full lock.
5. Choose Hybrid, Spring, or Manual centering and test the return delay/speed.
6. Keep Output Disabled while tuning the dial.
7. Test Keyboard output in a harmless text editor before using it in a game.
8. Stop capture to release outputs and remove the input hook.

## Local files

| Purpose | Location |
| --- | --- |
| Settings | `%APPDATA%\TheKnob\settings.json` |
| Named profiles | `%APPDATA%\TheKnob\profiles\<name>.json` |
| Startup and runtime diagnostics | `%LOCALAPPDATA%\TheKnob\startup.log` |

Settings and profiles are plain JSON and contain steering preferences only. They do not contain credentials.

## If the window does not appear

1. Open PowerShell in the extracted app folder.
2. Start `TheKnob.exe` from that terminal so any process-level failure is visible.
3. Open `%LOCALAPPDATA%\TheKnob\startup.log`.
4. Read the last recorded startup stage and the associated exception.
5. Keep Capture and Output disabled until the application opens correctly.

The app writes diagnostic messages on startup and records unhandled dispatcher/process failures. A missing or inaccessible log file does not itself prove the UI started; file writes are deliberately best-effort so diagnostics cannot block startup.

## Safety

The software is a convenience input tool, not a safety-critical control system. Test keyboard outputs in a safe application first. Some elevated games may require the app to run at the same integrity level to accept simulated input.
