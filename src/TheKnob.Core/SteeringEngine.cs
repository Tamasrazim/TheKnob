namespace TheKnob.Core;

public readonly record struct SteeringSnapshot(
    double Position, double OutputAxis, double AngleDegrees, bool IsReturning,
    bool IsCentered, long EventCount, int LastDirection);

public sealed class SteeringEngine
{
    private readonly object _gate = new();
    private SteeringSettings _settings;
    private double _position;
    private DateTimeOffset? _lastInput, _lastTick;
    private long _events;
    private int _lastDirection;

    public SteeringEngine(SteeringSettings settings)
    {
        _settings = settings.Clone();
        _settings.Normalize();
    }

    public void UpdateSettings(SteeringSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var copy = settings.Clone();
        copy.Normalize();
        lock (_gate) _settings = copy;
    }

    // direction: -1 = counter-clockwise/left, +1 = clockwise/right.
    public void ApplyDetent(int direction, DateTimeOffset? timestamp = null)
    {
        if (direction is not (-1 or 1)) return;
        var now = timestamp ?? DateTimeOffset.UtcNow;
        lock (_gate)
        {
            var sign = _settings.InvertDirection ? -direction : direction;
            var step = (_settings.SensitivityPercent / 100.0) / _settings.DetentsToFullLock;
            _position = Math.Clamp(_position + (sign * step), -1, 1);
            _lastInput = now;
            _lastTick = now;
            _lastDirection = sign;
            _events++;
        }
    }

    public SteeringSnapshot Tick(DateTimeOffset? timestamp = null)
    {
        var now = timestamp ?? DateTimeOffset.UtcNow;
        lock (_gate)
        {
            var previous = _lastTick ?? now.AddMilliseconds(-16);
            var dt = Math.Clamp((now - previous).TotalSeconds, 0, 0.05);
            _lastTick = now;
            var idle = _lastInput.HasValue ? (now - _lastInput.Value).TotalMilliseconds : double.MaxValue;
            var returning = _settings.CenteringMode switch
            {
                CenteringMode.Spring => _lastInput.HasValue && Math.Abs(_position) > 0,
                CenteringMode.Hybrid => _lastInput.HasValue && idle >= _settings.CenterReturnDelayMilliseconds && Math.Abs(_position) > 0,
                _ => false
            };
            if (returning && dt > 0)
            {
                var amount = (_settings.CenterReturnSpeedPercentPerSecond / 100.0) * dt;
                _position = MoveTowardZero(_position, amount);
                if (Math.Abs(_position) < 0.0005) _position = 0;
            }
            return Snapshot(returning);
        }
    }

    public SteeringSnapshot Reset()
    {
        lock (_gate)
        {
            _position = 0;
            _lastInput = DateTimeOffset.UtcNow;
            _lastTick = _lastInput;
            _lastDirection = 0;
            return Snapshot(false);
        }
    }

    public SteeringSnapshot Current { get { lock (_gate) return Snapshot(false); } }

    private SteeringSnapshot Snapshot(bool returning)
    {
        var exponent = _settings.ResponseCurve switch
        {
            ResponseCurve.Precision => 1.65,
            ResponseCurve.Aggressive => 0.72,
            _ => 1.0
        };
        var shaped = Math.Sign(_position) * Math.Pow(Math.Abs(_position), exponent);
        var deadzone = _settings.DeadzonePercent / 100.0;
        if (Math.Abs(shaped) <= deadzone) shaped = 0;
        else shaped = Math.Sign(shaped) * ((Math.Abs(shaped) - deadzone) / (1 - deadzone));
        return new SteeringSnapshot(_position, Math.Clamp(shaped, -1, 1),
            _position * _settings.MaximumSteeringAngleDegrees,
            returning && Math.Abs(_position) > 0, Math.Abs(_position) < 0.0005,
            _events, _lastDirection);
    }

    private static double MoveTowardZero(double value, double amount) =>
        value > 0 ? Math.Max(0, value - amount) : value < 0 ? Math.Min(0, value + amount) : 0;
}
