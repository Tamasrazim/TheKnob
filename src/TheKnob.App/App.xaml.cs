using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace TheKnob.App;

public partial class App : Application
{
    private static readonly string DiagnosticPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TheKnob",
        "startup.log");

    public static void WriteDiagnostic(string message)
    {
        try
        {
            var directory = Path.GetDirectoryName(DiagnosticPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.AppendAllText(DiagnosticPath, $"[{DateTimeOffset.Now:O}] {message}{Environment.NewLine}");
        }
        catch
        {
            // Diagnostic logging must never prevent startup or shutdown.
        }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        try
        {
            WriteDiagnostic("Application startup.");
            WriteDiagnostic("Creating main window.");
            var window = new MainWindow();
            MainWindow = window;
            window.Show();
            WriteDiagnostic("Main window shown successfully.");
        }
        catch (Exception ex)
        {
            WriteDiagnostic("STARTUP FAILURE: " + ex);
            MessageBox.Show(
                $"THE KNOB could not start.\n\nA diagnostic log was saved here:\n{DiagnosticPath}\n\n{ex.Message}",
                "THE KNOB startup error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        WriteDiagnostic("DISPATCHER FAILURE: " + e.Exception);
        MessageBox.Show(
            $"THE KNOB encountered an unexpected error.\n\nA diagnostic log was saved here:\n{DiagnosticPath}\n\n{e.Exception.Message}",
            "THE KNOB error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private void OnUnhandledException(object? sender, UnhandledExceptionEventArgs e) =>
        WriteDiagnostic("UNHANDLED FAILURE: " + e.ExceptionObject);

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        WriteDiagnostic("UNOBSERVED TASK FAILURE: " + e.Exception);
        e.SetObserved();
    }
}
