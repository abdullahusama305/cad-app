using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace JoistDetailer.Desktop;

public partial class App : Application
{
    private const string ProductName = "JoistDetailer";

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var uiReview = e.Args.Length == 2 && e.Args[0] == "--ui-review";
            var window = new MainWindow(uiReview);
            MainWindow = window;
            window.Show();
            if (uiReview)
            {
                window.Dispatcher.InvokeAsync(async () =>
                {
                    var result = await window.RunUiReview(e.Args[1]);
                    Shutdown(result);
                }, DispatcherPriority.ApplicationIdle);
            }
        }
        catch (Exception ex)
        {
            ReportFatalError("The application could not start.", ex);
            Shutdown(-1);
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        ReportFatalError("The application encountered an unexpected error and must close.", e.Exception);
        Shutdown(-1);
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
            WriteErrorLog("An unrecoverable application error occurred.", exception);
    }

    private static void ReportFatalError(string message, Exception exception)
    {
        var logPath = WriteErrorLog(message, exception);
        var logMessage = logPath is null
            ? "The diagnostic log could not be written."
            : $"Diagnostic details were saved to:\n{logPath}";

        MessageBox.Show($"{message}\n\n{exception.Message}\n\n{logMessage}",
            "Joist Detailer could not continue", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private static string? WriteErrorLog(string message, Exception exception)
    {
        try
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ProductName);
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "startup-error.log");
            var details = new StringBuilder()
                .AppendLine(DateTimeOffset.Now.ToString("O"))
                .AppendLine(message)
                .AppendLine($"OS: {Environment.OSVersion}")
                .AppendLine($"Runtime: {Environment.Version}")
                .AppendLine($"Base directory: {AppContext.BaseDirectory}")
                .AppendLine()
                .AppendLine(exception.ToString())
                .ToString();
            File.WriteAllText(path, details);
            return path;
        }
        catch
        {
            return null;
        }
    }

    internal static void LogNonFatal(string message, Exception exception) =>
        WriteErrorLog(message, exception);
}
