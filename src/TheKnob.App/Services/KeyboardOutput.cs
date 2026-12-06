using System.Runtime.InteropServices;
using System.Windows.Input;

namespace TheKnob.App.Services;

public sealed class KeyboardOutput : IDisposable
{
    private ushort? _active;
    private bool _disposed;

    public void Apply(double axis, string left, string right, double thresholdPercent)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var threshold = Math.Clamp(thresholdPercent, 1, 40) / 100.0;
        ushort? desired = axis <= -threshold ? Resolve(left, Key.A) : axis >= threshold ? Resolve(right, Key.D) : null;
        if (desired == _active) return;
        Release();
        if (desired.HasValue) { Send(desired.Value, false); _active = desired; }
    }

    public void Release()
    {
        if (!_active.HasValue) return;
        var key = _active.Value;
        _active = null;
        try { Send(key, true); } catch { }
    }

    private static ushort Resolve(string name, Key fallback)
    {
        if (Enum.TryParse<Key>(name, true, out var key) && key != Key.None)
        {
            var vk = KeyInterop.VirtualKeyFromKey(key);
            if (vk is > 0 and <= ushort.MaxValue) return (ushort)vk;
        }
        return (ushort)KeyInterop.VirtualKeyFromKey(fallback);
    }

    private static void Send(ushort key, bool keyUp)
    {
        var input = new NativeInput
        {
            Type = 1,
            Union = new InputUnion
            {
                Keyboard = new KeyboardInput
                {
                    VirtualKey = key,
                    Flags = (IsExtended(key) ? 0x0001u : 0u) | (keyUp ? 0x0002u : 0u)
                }
            }
        };
        if (SendInput(1, [input], Marshal.SizeOf<NativeInput>()) != 1)
            throw new InvalidOperationException($"SendInput failed: {Marshal.GetLastWin32Error()}");
    }

    private static bool IsExtended(ushort key) => key is >= 0x21 and <= 0x28 or 0x2D or 0x2E or 0x5B or 0x5C or 0x5D;

    public void Dispose() { if (_disposed) return; Release(); _disposed = true; }

    [StructLayout(LayoutKind.Sequential)] private struct NativeInput { public uint Type; public InputUnion Union; }
    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public KeyboardInput Keyboard;
        [FieldOffset(0)] public MouseInput Mouse; // Keeps sizeof(INPUT) correct on both x86 and x64.
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput { public int Dx, Dy; public uint MouseData, Flags, Time; public nuint ExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput { public ushort VirtualKey, ScanCode; public uint Flags, Time; public nuint ExtraInfo; }
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, [In] NativeInput[] inputs, int size);
}
