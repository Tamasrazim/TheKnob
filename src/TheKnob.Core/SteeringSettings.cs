namespace TheKnob.Core;

public enum CenteringMode { Manual, Spring, Hybrid }
public enum ResponseCurve { Linear, Precision, Aggressive }
public enum OutputMode { Disabled, Keyboard, VJoyDirectInput }

public sealed class SteeringSettings
{
    public double SensitivityPercent { get; set; } = 100;
    public int DetentsPerRevolution { get; set; } = 24;
    public double KnobTurnsToFullLock { get; set; } = 1.5;
    public double MaximumSteeringAngleDegrees { get; set; } = 540;
    public CenteringMode CenteringMode { get; set; } = CenteringMode.Hybrid;
    public int CenterReturnDelayMilliseconds { get; set; } = 180;
    public double CenterReturnSpeedPercentPerSecond { get; set; } = 110;
    public double DeadzonePercent { get; set; } = 2;
    public ResponseCurve ResponseCurve { get; set; } = ResponseCurve.Linear;
    public bool InvertDirection { get; set; }
    public OutputMode OutputMode { get; set; } = OutputMode.Disabled;
    public string LeftKey { get; set; } = "A";
    public string RightKey { get; set; } = "D";
    public double KeyboardActivationPercent { get; set; } = 8;
    public int VJoyDeviceId { get; set; } = 1;

    public double DetentsToFullLock => Math.Max(1, DetentsPerRevolution * KnobTurnsToFullLock);
    public SteeringSettings Clone() => (SteeringSettings)MemberwiseClone();

    public void Normalize()
    {
        SensitivityPercent = Finite(SensitivityPercent, 100, 10, 400);
        DetentsPerRevolution = Math.Clamp(DetentsPerRevolution, 4, 120);
        KnobTurnsToFullLock = Finite(KnobTurnsToFullLock, 1.5, 0.25, 12);
        MaximumSteeringAngleDegrees = Finite(MaximumSteeringAngleDegrees, 540, 90, 1080);
        CenterReturnDelayMilliseconds = Math.Clamp(CenterReturnDelayMilliseconds, 0, 2000);
        CenterReturnSpeedPercentPerSecond = Finite(CenterReturnSpeedPercentPerSecond, 110, 5, 600);
        DeadzonePercent = Finite(DeadzonePercent, 2, 0, 20);
        KeyboardActivationPercent = Finite(KeyboardActivationPercent, 8, 1, 40);
        VJoyDeviceId = Math.Clamp(VJoyDeviceId, 1, 16);
        if (!Enum.IsDefined(CenteringMode)) CenteringMode = CenteringMode.Hybrid;
        if (!Enum.IsDefined(ResponseCurve)) ResponseCurve = ResponseCurve.Linear;
        if (!Enum.IsDefined(OutputMode)) OutputMode = OutputMode.Disabled;
        LeftKey = CleanKey(LeftKey, "A");
        RightKey = CleanKey(RightKey, "D");
        if (string.Equals(LeftKey, RightKey, StringComparison.OrdinalIgnoreCase))
        {
            LeftKey = "A";
            RightKey = "D";
        }
    }

    private static double Finite(double value, double fallback, double min, double max) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;

    private static string CleanKey(string? value, string fallback)
    {
        var result = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        return result.Length is > 0 and <= 16 ? result : fallback;
    }
}
