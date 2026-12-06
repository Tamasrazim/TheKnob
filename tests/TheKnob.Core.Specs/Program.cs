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
Console.WriteLine("All steering engine checks passed.");
