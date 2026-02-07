using System.Windows;
using QueryGetter.Services;

namespace QueryGetter
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            LoggingService.Instance.LogActivity("Application Startup", "Xportly application starting");
        }

        protected override void OnExit(ExitEventArgs e)
        {
            LoggingService.Instance.LogActivity("Application Shutdown", $"Xportly application closing. Exit code: {e.ApplicationExitCode}");
            base.OnExit(e);
        }
    }
}

