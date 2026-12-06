using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TheKnob.App.Services;

// Initial input bridge: Windows volume media-key events, not raw HID reports.
public sealed class LowLevelKeyboardHook : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100, WmKeyUp = 0x0101, WmSysKeyDown = 0x0104, WmSysKeyUp = 0x0105;
    private const uint VkVolumeDown = 0xAE, VkVolumeUp = 0xAF, LlkhfInjected = 0x10;
    private HookProc? _callback;
    private nint _hook;
    private bool _upHeld, _downHeld;

    public event Action<int, string>? Detent;

    public void Start()
    {
        if (_hook != 0) return;
        _callback = OnHook;
        using var process = Process.GetCurrentProcess();
        using var module = process.MainModule;
        _hook = SetWindowsHookEx(WhKeyboardLl, _callback, GetModuleHandle(module?.ModuleName), 0);
        if (_hook == 0) throw new InvalidOperationException($"Could not install keyboard hook (Win32 error {Marshal.GetLastWin32Error()}).");
    }

    private nint OnHook(int code, nint message, nint dataPointer)
    {
        if (code >= 0)
        {
            var data = Marshal.PtrToStructure<KeyboardData>(dataPointer);
            var msg = unchecked((int)message.ToInt64());
            var down = msg is WmKeyDown or WmSysKeyDown;
            var up = msg is WmKeyUp or WmSysKeyUp;
            if ((data.Flags & LlkhfInjected) == 0 && data.VirtualKey is VkVolumeUp or VkVolumeDown)
            {
                if (data.VirtualKey == VkVolumeUp)
                {
                    if (down && !_upHeld) { _upHeld = true; Detent?.Invoke(1, "Volume Up"); }
                    if (up) _upHeld = false;
                }
                else
                {
                    if (down && !_downHeld) { _downHeld = true; Detent?.Invoke(-1, "Volume Down"); }
                    if (up) _downHeld = false;
                }
                return 1;
            }
        }
        return CallNextHookEx(_hook, code, message, dataPointer);
    }

    public void Dispose()
    {
        if (_hook != 0) { UnhookWindowsHookEx(_hook); _hook = 0; }
        _callback = null;
        _upHeld = _downHeld = false;
        GC.SuppressFinalize(this);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardData { public uint VirtualKey, ScanCode, Flags, Time; public nuint ExtraInfo; }
    private delegate nint HookProc(int code, nint message, nint data);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint SetWindowsHookEx(int idHook, HookProc callback, nint module, uint threadId);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] private static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint GetModuleHandle(string? moduleName);
}
