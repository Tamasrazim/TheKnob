using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using TheKnob.App.Services;
using TheKnob.Core;

namespace TheKnob.App;

public partial class MainWindow : Window
{
    private readonly string _appDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TheKnob");
    private readonly JsonSerializerOptions _json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    private readonly LowLevelKeyboardHook _hook = new();
    private readonly KeyboardOutput _keyboard = new();
    private readonly VJoyOutput _vjoy = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private SteeringSettings _settings;
    private readonly SteeringEngine _engine;
    private bool _loading, _capturing, _calibrating, _outputFaulted;
    private int _calibrationEvents;

    public MainWindow()
    {
        App.WriteDiagnostic("MainWindow: entering constructor.");
        InitializeComponent();
        App.WriteDiagnostic("MainWindow: XAML initialized.");
        Directory.CreateDirectory(_appDirectory);
        _settings = LoadSettings();
        App.WriteDiagnostic("MainWindow: settings loaded.");
        _engine = new SteeringEngine(_settings);
        _hook.Detent += Hook_Detent;
        App.WriteDiagnostic("MainWindow: steering engine and input bridge created.");
        PopulateControls();
        App.WriteDiagnostic("MainWindow: controls populated.");
        _timer.Tick += Timer_Tick;
        _timer.Start();
        UpdateOutputLabel();
        App.WriteDiagnostic("MainWindow: constructor complete.");
    }

    private SteeringSettings LoadSettings()
    {
        var path = Path.Combine(_appDirectory, "settings.json");
        try
        {
            if (File.Exists(path))
            {
                var loaded = JsonSerializer.Deserialize<SteeringSettings>(File.ReadAllText(path), _json);
                if (loaded is not null) { loaded.Normalize(); return loaded; }
            }
        }
        catch (Exception ex)
        {
            App.WriteDiagnostic("Settings load failed; defaults will be used: " + ex);
        }
        var defaults = new SteeringSettings();
        defaults.Normalize();
        return defaults;
    }

    private void PopulateControls()
    {
        _loading = true;
        SensitivitySlider.Value = _settings.SensitivityPercent;
        DetentsSlider.Value = _settings.DetentsPerRevolution;
        TurnsSlider.Value = _settings.KnobTurnsToFullLock;
        MaxAngleSlider.Value = _settings.MaximumSteeringAngleDegrees;
        DeadzoneSlider.Value = _settings.DeadzonePercent;
        DelaySlider.Value = _settings.CenterReturnDelayMilliseconds;
        ReturnSpeedSlider.Value = _settings.CenterReturnSpeedPercentPerSecond;
        ThresholdSlider.Value = _settings.KeyboardActivationPercent;
        CenteringCombo.SelectedItem = CenteringCombo.Items.Cast<ComboBoxItem>().First(x => (string)x.Content == _settings.CenteringMode.ToString());
        CurveCombo.SelectedItem = CurveCombo.Items.Cast<ComboBoxItem>().First(x => (string)x.Content == _settings.ResponseCurve.ToString());
        var outputName = _settings.OutputMode switch
        {
            OutputMode.VJoyDirectInput => "vJoy DirectInput",
            _ => _settings.OutputMode.ToString()
        };
        OutputCombo.SelectedItem = OutputCombo.Items.Cast<ComboBoxItem>().First(x => (string)x.Content == outputName);
        InvertCheck.IsChecked = _settings.InvertDirection;
        LeftKeyBox.Text = _settings.LeftKey;
        RightKeyBox.Text = _settings.RightKey;
        VJoyIdBox.Text = _settings.VJoyDeviceId.ToString();
        ProfileNameBox.Text = "Default";
        _loading = false;
        UpdateSettingLabels();
    }

    private void SettingChanged(object sender, RoutedEventArgs e) => ApplyControlSettings();

    private void TextSettingChanged(object sender, TextChangedEventArgs e) => ApplyControlSettings();

    private void ApplyControlSettings()
    {
        if (_loading || SensitivitySlider is null) return;
        _outputFaulted = false;
        ReadControlsIntoSettings();
        _engine.UpdateSettings(_settings);
        UpdateSettingLabels();
        UpdateOutputLabel();
    }

    private void ReadControlsIntoSettings()
    {
        _settings.SensitivityPercent = SensitivitySlider.Value;
        _settings.DetentsPerRevolution = (int)Math.Round(DetentsSlider.Value);
        _settings.KnobTurnsToFullLock = TurnsSlider.Value;
        _settings.MaximumSteeringAngleDegrees = MaxAngleSlider.Value;
        _settings.DeadzonePercent = DeadzoneSlider.Value;
        _settings.CenterReturnDelayMilliseconds = (int)Math.Round(DelaySlider.Value);
        _settings.CenterReturnSpeedPercentPerSecond = ReturnSpeedSlider.Value;
        _settings.KeyboardActivationPercent = ThresholdSlider.Value;
        _settings.CenteringMode = Enum.TryParse<CenteringMode>((CenteringCombo.SelectedItem as ComboBoxItem)?.Content?.ToString(), out var center) ? center : CenteringMode.Hybrid;
        _settings.ResponseCurve = Enum.TryParse<ResponseCurve>((CurveCombo.SelectedItem as ComboBoxItem)?.Content?.ToString(), out var curve) ? curve : ResponseCurve.Linear;
        _settings.OutputMode = (OutputCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() switch
        {
            "Keyboard" => OutputMode.Keyboard,
            "vJoy DirectInput" => OutputMode.VJoyDirectInput,
            _ => OutputMode.Disabled
        };
        _settings.InvertDirection = InvertCheck.IsChecked == true;
        _settings.LeftKey = string.IsNullOrWhiteSpace(LeftKeyBox.Text) ? "A" : LeftKeyBox.Text.Trim();
        _settings.RightKey = string.IsNullOrWhiteSpace(RightKeyBox.Text) ? "D" : RightKeyBox.Text.Trim();
        if (int.TryParse(VJoyIdBox.Text, out var id)) _settings.VJoyDeviceId = id;
        _settings.Normalize();

        // Keep the visible key fields in sync when normalization rejects duplicate keys.
        if (!string.Equals(LeftKeyBox.Text, _settings.LeftKey, StringComparison.Ordinal)
            || !string.Equals(RightKeyBox.Text, _settings.RightKey, StringComparison.Ordinal))
        {
            var wasLoading = _loading;
            _loading = true;
            LeftKeyBox.Text = _settings.LeftKey;
            RightKeyBox.Text = _settings.RightKey;
            _loading = wasLoading;
        }
    }

    private void UpdateSettingLabels()
    {
        SensitivityValue.Text = $"{_settings.SensitivityPercent:0}%";
        DetentsValue.Text = _settings.DetentsPerRevolution.ToString();
        var effectiveDetents = _settings.DetentsToFullLock / (_settings.SensitivityPercent / 100.0);
        TurnsValue.Text = $"{_settings.KnobTurnsToFullLock:0.00} turns · {Math.Ceiling(effectiveDetents):0} detents";
        MaxAngleValue.Text = $"{_settings.MaximumSteeringAngleDegrees:0}°";
        DeadzoneValue.Text = $"{_settings.DeadzonePercent:0.0}%";
        DelayValue.Text = $"{_settings.CenterReturnDelayMilliseconds} ms";
        ReturnSpeedValue.Text = $"{_settings.CenterReturnSpeedPercentPerSecond:0}% / s";
        ThresholdValue.Text = $"{_settings.KeyboardActivationPercent:0.0}%";
    }

    private void CaptureButton_Click(object sender, RoutedEventArgs e)
    {
        if (_capturing) StopCapture(); else StartCapture();
    }

    private void StartCapture()
    {
        ReadControlsIntoSettings();
        _engine.UpdateSettings(_settings);
        try
        {
            _hook.Start();
            _outputFaulted = false;
            _capturing = true;
            CaptureButton.Content = "STOP CAPTURE";
            StatusDot.Fill = new SolidColorBrush(Color.FromRgb(217, 255, 101));
            CaptureStatus.Text = "CAPTURE ACTIVE";
            CaptureStatus.Foreground = Brushes.White;
            FooterStatus.Text = "Listening for Windows Volume Up/Down events";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Input capture failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void StopCapture()
    {
        _capturing = false;
        _outputFaulted = false;
        if (_calibrating)
        {
            _calibrating = false;
            CalibrationButton.Content = "START ONE-REVOLUTION CALIBRATION";
            CalibrationStatus.Text = "Calibration cancelled because capture stopped.";
        }
        _hook.Dispose();
        _keyboard.Release();
        _vjoy.Disconnect();
        CaptureButton.Content = "START CAPTURE";
        StatusDot.Fill = new SolidColorBrush(Color.FromRgb(119, 125, 135));
        CaptureStatus.Text = "CAPTURE OFF";
        CaptureStatus.Foreground = new SolidColorBrush(Color.FromRgb(178, 183, 192));
        FooterStatus.Text = "Capture stopped · output released";
    }

    private void Hook_Detent(int direction, string label)
    {
        Dispatcher.InvokeAsync(() =>
        {
            var now = DateTime.Now.ToString("HH:mm:ss.fff");
            InputEventsList.Items.Insert(0, $"{now}   {label,-12}   {(direction > 0 ? "RIGHT  +1" : "LEFT   -1")}");
            while (InputEventsList.Items.Count > 100) InputEventsList.Items.RemoveAt(InputEventsList.Items.Count - 1);
            if (_calibrating) { _calibrationEvents++; CalibrationStatus.Text = $"{_calibrationEvents} detents counted. Complete one full turn to finish."; return; }
            if (_capturing) _engine.ApplyDetent(direction);
        });
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        var snapshot = _engine.Tick();
        AngleText.Text = $"{snapshot.AngleDegrees:+0.0;-0.0;0.0}°";
        AxisText.Text = $"{snapshot.OutputAxis * 100:+0.0;-0.0;0.0}%";
        WheelNeedleTransform.Angle = snapshot.Position * 155;
        SteeringBar.Value = 50 + snapshot.OutputAxis * 50;
        EventCountText.Text = snapshot.EventCount.ToString("N0");
        DirectionText.Text = snapshot.LastDirection switch { > 0 => "Last event: clockwise / right", < 0 => "Last event: counter-clockwise / left", _ => "Waiting for knob movement" };
        ReturnStatus.Text = snapshot.IsCentered ? "CENTRED" : snapshot.IsReturning ? "RETURNING" : "HELD";
        if (_capturing) ApplyOutput(snapshot.OutputAxis);
    }

    private void ApplyOutput(double axis)
    {
        if (_outputFaulted) return;
        try
        {
            switch (_settings.OutputMode)
            {
                case OutputMode.Keyboard:
                    _vjoy.Disconnect();
                    _keyboard.Apply(axis, _settings.LeftKey, _settings.RightKey, _settings.KeyboardActivationPercent);
                    OutputStatusText.Text = $"Keyboard · {_settings.LeftKey} / {_settings.RightKey}";
                    break;
                case OutputMode.VJoyDirectInput:
                    _keyboard.Release();
                    _vjoy.Connect((uint)_settings.VJoyDeviceId);
                    _vjoy.SetAxis(axis);
                    OutputStatusText.Text = $"vJoy DirectInput · device {_settings.VJoyDeviceId}";
                    break;
                default:
                    _keyboard.Release();
                    _vjoy.Disconnect();
                    OutputStatusText.Text = "Disabled (safe mode)";
                    break;
            }
        }
        catch (Exception ex)
        {
            _keyboard.Release();
            _vjoy.Disconnect();
            _outputFaulted = true;
            OutputStatusText.Text = "Output error";
            FooterStatus.Text = ex.Message;
        }
    }

    private void UpdateOutputLabel()
    {
        OutputStatusText.Text = _settings.OutputMode switch
        {
            OutputMode.Keyboard => $"Keyboard · {_settings.LeftKey} / {_settings.RightKey}",
            OutputMode.VJoyDirectInput => $"vJoy DirectInput · device {_settings.VJoyDeviceId}",
            _ => "Disabled (safe mode)"
        };
    }

    private void CenterButton_Click(object sender, RoutedEventArgs e)
    {
        _engine.Reset();
        _keyboard.Release();
        try { if (_settings.OutputMode == OutputMode.VJoyDirectInput && _capturing) _vjoy.SetAxis(0); } catch { }
    }

    private void ApplySettingsButton_Click(object sender, RoutedEventArgs e)
    {
        _outputFaulted = false;
        ReadControlsIntoSettings();
        _engine.UpdateSettings(_settings);
        UpdateSettingLabels();
        UpdateOutputLabel();
        FooterStatus.Text = "Steering settings applied";
    }

    private void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        ReadControlsIntoSettings();
        _engine.UpdateSettings(_settings);
        var path = Path.Combine(_appDirectory, "settings.json");
        try
        {
            WriteJsonAtomically(path, _settings);
            UpdateSettingLabels();
            FooterStatus.Text = $"Settings saved · {path}";
        }
        catch (Exception ex)
        {
            App.WriteDiagnostic("Settings save failed: " + ex);
            FooterStatus.Text = $"Could not save settings · {ex.Message}";
        }
    }

    private void SaveProfileButton_Click(object sender, RoutedEventArgs e)
    {
        ReadControlsIntoSettings();
        _engine.UpdateSettings(_settings);
        var name = SafeProfileName(ProfileNameBox.Text);
        var folder = Path.Combine(_appDirectory, "profiles");
        var path = Path.Combine(folder, name + ".json");
        try
        {
            WriteJsonAtomically(path, _settings);
            UpdateSettingLabels();
            FooterStatus.Text = $"Profile saved · {name}";
        }
        catch (Exception ex)
        {
            App.WriteDiagnostic($"Profile save failed ({name}): " + ex);
            FooterStatus.Text = $"Could not save profile · {ex.Message}";
        }
    }

    private void WriteJsonAtomically<T>(string path, T value)
    {
        var directory = Path.GetDirectoryName(path);
        if (string.IsNullOrWhiteSpace(directory))
            throw new InvalidOperationException("The settings path has no parent directory.");

        Directory.CreateDirectory(directory);
        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(value, _json));
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
            catch (Exception cleanupError)
            {
                App.WriteDiagnostic("Temporary settings cleanup failed: " + cleanupError.Message);
            }
        }
    }

    private void LoadProfileButton_Click(object sender, RoutedEventArgs e)
    {
        var name = SafeProfileName(ProfileNameBox.Text);
        var path = Path.Combine(_appDirectory, "profiles", name + ".json");
        if (!File.Exists(path))
        {
            MessageBox.Show(this, $"Profile '{name}' was not found.", "Load profile", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try
        {
            var loaded = JsonSerializer.Deserialize<SteeringSettings>(File.ReadAllText(path), _json);
            if (loaded is null) throw new InvalidDataException("Profile is empty.");
            loaded.Normalize();
            _outputFaulted = false;
            _settings = loaded;
            _engine.UpdateSettings(_settings);
            PopulateControls();
            FooterStatus.Text = $"Profile loaded · {name}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not load profile", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string SafeProfileName(string? value)
    {
        var name = string.IsNullOrWhiteSpace(value) ? "Default" : value.Trim();
        foreach (var invalid in Path.GetInvalidFileNameChars()) name = name.Replace(invalid, '_');
        return name.Length > 48 ? name[..48] : name;
    }

    private void CalibrationButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_calibrating)
        {
            if (!_capturing)
            {
                MessageBox.Show(this, "Start Capture first, then start calibration.", "Calibration", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _calibrating = true;
            _calibrationEvents = 0;
            CalibrationButton.Content = "FINISH CALIBRATION";
            CalibrationStatus.Text = "Turn the knob exactly one full revolution.";
            FooterStatus.Text = "Calibration is counting detents";
            return;
        }
        FinishCalibration();
    }

    private void FinishCalibration()
    {
        _calibrating = false;
        CalibrationButton.Content = "START ONE-REVOLUTION CALIBRATION";
        if (_calibrationEvents is >= 4 and <= 120)
        {
            _settings.DetentsPerRevolution = _calibrationEvents;
            _loading = true;
            DetentsSlider.Value = _calibrationEvents;
            _loading = false;
            _engine.UpdateSettings(_settings);
            UpdateSettingLabels();
            CalibrationStatus.Text = $"Calibrated: {_calibrationEvents} detents per revolution.";
        }
        else CalibrationStatus.Text = $"Calibration rejected ({_calibrationEvents} events). Expected 4–120. Try again.";
        FooterStatus.Text = "Calibration finished";
    }

    private void ClearMonitorButton_Click(object sender, RoutedEventArgs e) => InputEventsList.Items.Clear();

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _timer.Stop();
        StopCapture();
        _keyboard.Dispose();
        _vjoy.Dispose();
    }
}
