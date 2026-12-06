using System.Runtime.InteropServices;

namespace TheKnob.App.Services;

// Optional DirectInput axis bridge. Requires a separately installed vJoy driver.
public sealed class VJoyOutput : IDisposable
{
    private const uint HidUsageX = 0x30;
    private bool _acquired;
    private uint _deviceId;
    private int _minimum, _maximum;

    public void Connect(uint deviceId)
    {
        if (_acquired && _deviceId == deviceId) return;
        Disconnect();
        if (!vJoyEnabled()) throw new InvalidOperationException("vJoy is not installed or enabled.");
        var status = GetVJDStatus(deviceId);
        if (status == 1)
        {
            if (!AcquireVJD(deviceId)) throw new InvalidOperationException("Could not acquire the selected vJoy device.");
            _acquired = true;
        }
        else if (status == 0) _acquired = true;
        else throw new InvalidOperationException(status switch
        {
            2 => "The selected vJoy device is busy in another application.",
            3 => "The selected vJoy device does not exist.",
            _ => "The selected vJoy device is unavailable."
        });

        _deviceId = deviceId;
        if (!GetVJDAxisMin(deviceId, out _minimum, HidUsageX) || !GetVJDAxisMax(deviceId, out _maximum, HidUsageX))
        {
            Disconnect();
            throw new InvalidOperationException("The selected vJoy device has no X axis.");
        }
    }

    public void SetAxis(double value)
    {
        if (!_acquired) throw new InvalidOperationException("vJoy is not connected.");
        var normalized = Math.Clamp(value, -1, 1);
        var raw = (int)Math.Round(_minimum + ((normalized + 1) / 2) * (_maximum - _minimum));
        if (!SetAxis(raw, _deviceId, HidUsageX)) throw new InvalidOperationException("vJoy rejected the steering axis update.");
    }

    public void Disconnect()
    {
        if (!_acquired) return;
        try { SetAxis(0); } catch { }
        try { RelinquishVJD(_deviceId); } catch { }
        _acquired = false;
    }

    public void Dispose() => Disconnect();

    [DllImport("vJoyInterface.dll", CallingConvention = CallingConvention.Cdecl)] private static extern bool vJoyEnabled();
    [DllImport("vJoyInterface.dll", CallingConvention = CallingConvention.Cdecl)] private static extern int GetVJDStatus(uint rId);
    [DllImport("vJoyInterface.dll", CallingConvention = CallingConvention.Cdecl)] private static extern bool AcquireVJD(uint rId);
    [DllImport("vJoyInterface.dll", CallingConvention = CallingConvention.Cdecl)] private static extern void RelinquishVJD(uint rId);
    [DllImport("vJoyInterface.dll", CallingConvention = CallingConvention.Cdecl)] private static extern bool GetVJDAxisMin(uint rId, out int minimum, uint axis);
    [DllImport("vJoyInterface.dll", CallingConvention = CallingConvention.Cdecl)] private static extern bool GetVJDAxisMax(uint rId, out int maximum, uint axis);
    [DllImport("vJoyInterface.dll", CallingConvention = CallingConvention.Cdecl)] private static extern bool SetAxis(int value, uint rId, uint axis);
}
