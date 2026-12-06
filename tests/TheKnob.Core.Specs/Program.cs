using TheKnob.Core;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception("FAIL: " + message);
    Console.WriteLine("PASS: " + message);
}

var epoch = DateTimeOffset.UnixEpoch;
var manual = new SteeringSettings { CenteringMode = CenteringMode.Manual, DetentsPerRevolution = 24, KnobTurnsToFullLock = 1.5 };
var engine = new SteeringEngine(manual);
for (var i = 0; i < 36; i++) engine.ApplyDetent(1, epoch.AddMilliseconds(i * 5));
Check(Math.Abs(engine.Current.Position - 1) < 0.0001, "one and a half turns reaches full right lock");
for (var i = 0; i < 36; i++) engine.ApplyDetent(-1, epoch.AddSeconds(1).AddMilliseconds(i * 5));
Check(Math.Abs(engine.Current.Position) < 0.0001, "counter-rotation returns to centre in manual mode");

var inverted = new SteeringEngine(new SteeringSettings { InvertDirection = true, CenteringMode = CenteringMode.Manual });
inverted.ApplyDetent(1, epoch);
Check(inverted.Current.Position < 0, "direction inversion reverses clockwise input");

var hybrid = new SteeringEngine(new SteeringSettings { CenteringMode = CenteringMode.Hybrid, CenterReturnDelayMilliseconds = 180, CenterReturnSpeedPercentPerSecond = 100, DeadzonePercent = 0 });
for (var i = 0; i < 10; i++) hybrid.ApplyDetent(1, epoch.AddMilliseconds(i * 5));
var held = hybrid.Tick(epoch.AddMilliseconds(100));
Check(!held.IsReturning, "hybrid mode waits for the configured idle delay");
var returning = hybrid.Tick(epoch.AddMilliseconds(250));
Check(returning.IsReturning && returning.Position < held.Position, "hybrid mode begins spring return after the delay");

var spring = new SteeringEngine(new SteeringSettings { CenteringMode = CenteringMode.Spring, CenterReturnSpeedPercentPerSecond = 100, DeadzonePercent = 0 });
spring.ApplyDetent(1, epoch);
Check(spring.Tick(epoch.AddMilliseconds(20)).IsReturning, "spring mode returns immediately after input");

var manualHoldEngine = new SteeringEngine(new SteeringSettings { CenteringMode = CenteringMode.Manual, DeadzonePercent = 0 });
manualHoldEngine.ApplyDetent(1, epoch);
var manualHold = manualHoldEngine.Tick(epoch.AddSeconds(1));
Check(!manualHold.IsReturning && manualHold.Position > 0, "manual mode holds steering without returning");

var bounded = new SteeringEngine(new SteeringSettings { CenteringMode = CenteringMode.Manual });
for (var i = 0; i < 1000; i++) bounded.ApplyDetent(1, epoch.AddMilliseconds(i));
Check(Math.Abs(bounded.Current.Position - 1) < 0.0001, "steering is clamped at full lock");

var highSensitivity = new SteeringEngine(new SteeringSettings
{
    SensitivityPercent = 200,
    DetentsPerRevolution = 24,
    KnobTurnsToFullLock = 1.5,
    CenteringMode = CenteringMode.Manual,
    DeadzonePercent = 0
});
for (var i = 0; i < 18; i++) highSensitivity.ApplyDetent(1, epoch.AddMilliseconds(i));
Check(Math.Abs(highSensitivity.Current.Position - 1) < 0.0001, "200% sensitivity halves the detents needed for full lock");

var lowSensitivity = new SteeringEngine(new SteeringSettings
{
    SensitivityPercent = 50,
    DetentsPerRevolution = 24,
    KnobTurnsToFullLock = 1.5,
    CenteringMode = CenteringMode.Manual,
    DeadzonePercent = 0
});
for (var i = 0; i < 72; i++) lowSensitivity.ApplyDetent(1, epoch.AddMilliseconds(i));
Check(Math.Abs(lowSensitivity.Current.Position - 1) < 0.0001, "50% sensitivity doubles the detents needed for full lock");

var angleMapping = new SteeringEngine(new SteeringSettings
{
    DetentsPerRevolution = 4,
    KnobTurnsToFullLock = 1,
    MaximumSteeringAngleDegrees = 270,
    CenteringMode = CenteringMode.Manual,
    DeadzonePercent = 0
});
for (var i = 0; i < 4; i++) angleMapping.ApplyDetent(1, epoch.AddMilliseconds(i));
Check(Math.Abs(angleMapping.Current.AngleDegrees - 270) < 0.0001, "maximum steering angle maps full lock to the configured wheel angle");
Check(Math.Abs(angleMapping.Current.OutputAxis - 1) < 0.0001, "steering output remains normalized to the -1 to +1 axis");

var deadzone = new SteeringEngine(new SteeringSettings
{
    DetentsPerRevolution = 4,
    KnobTurnsToFullLock = 1,
    DeadzonePercent = 10,
    CenteringMode = CenteringMode.Manual
});
deadzone.ApplyDetent(1, epoch);
Check(Math.Abs(deadzone.Current.Position - 0.25) < 0.0001, "deadzone does not alter the underlying steering position");
Check(Math.Abs(deadzone.Current.OutputAxis - (1.0 / 6.0)) < 0.0001, "deadzone is removed and the remaining output is rescaled");

var linear = new SteeringEngine(new SteeringSettings
{
    DetentsPerRevolution = 4, KnobTurnsToFullLock = 1, DeadzonePercent = 0,
    ResponseCurve = ResponseCurve.Linear, CenteringMode = CenteringMode.Manual
});
var precision = new SteeringEngine(new SteeringSettings
{
    DetentsPerRevolution = 4, KnobTurnsToFullLock = 1, DeadzonePercent = 0,
    ResponseCurve = ResponseCurve.Precision, CenteringMode = CenteringMode.Manual
});
var aggressive = new SteeringEngine(new SteeringSettings
{
    DetentsPerRevolution = 4, KnobTurnsToFullLock = 1, DeadzonePercent = 0,
    ResponseCurve = ResponseCurve.Aggressive, CenteringMode = CenteringMode.Manual
});
linear.ApplyDetent(1, epoch);
precision.ApplyDetent(1, epoch);
aggressive.ApplyDetent(1, epoch);
Check(aggressive.Current.OutputAxis > linear.Current.OutputAxis, "aggressive curve gives more output near centre");
Check(linear.Current.OutputAxis > precision.Current.OutputAxis, "precision curve gives finer control near centre");

var noOp = new SteeringEngine(new SteeringSettings { CenteringMode = CenteringMode.Manual });
noOp.ApplyDetent(0, epoch);
Check(noOp.Current.EventCount == 0 && noOp.Current.Position == 0, "invalid detent directions are ignored");

var settingsClone = new SteeringSettings { SensitivityPercent = 100, CenteringMode = CenteringMode.Manual };
var clonedEngine = new SteeringEngine(settingsClone);
settingsClone.SensitivityPercent = 400;
clonedEngine.ApplyDetent(1, epoch);
Check(Math.Abs(clonedEngine.Current.Position - 1.0 / 36.0) < 0.0001, "engine settings are isolated from later caller mutations");

var resetSnapshot = bounded.Reset();
Check(resetSnapshot.IsCentered && resetSnapshot.LastDirection == 0, "manual centre action resets the virtual wheel state");

var settings = new SteeringSettings
{
    SensitivityPercent = double.NaN,
    DetentsPerRevolution = 500,
    KnobTurnsToFullLock = 0,
    MaximumSteeringAngleDegrees = double.PositiveInfinity,
    DeadzonePercent = 90,
    LeftKey = "A",
    RightKey = "a"
};
settings.Normalize();
Check(settings.SensitivityPercent == 100, "non-finite sensitivity returns to its safe default");
Check(settings.DetentsPerRevolution == 120 && settings.KnobTurnsToFullLock == 0.25, "rotation settings are bounded to supported ranges");
Check(settings.MaximumSteeringAngleDegrees == 540 && settings.DeadzonePercent == 20, "angle and deadzone values are bounded");
Check(settings.LeftKey == "A" && settings.RightKey == "D", "duplicate keyboard directions are replaced with distinct defaults");

Console.WriteLine("All steering engine checks passed.");
