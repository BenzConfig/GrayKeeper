using GrayKeeper.Views;
using System.Media;
using System.Windows;

namespace GrayKeeper;

public partial class App : Application
{
    private static Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        const string mutexName = "GRAYKEEPER_MUTEX";
        _mutex = new Mutex(true, mutexName, out bool createdNew);

        if (!createdNew)
        {
            SystemSounds.Exclamation.Play();

            var warning = new NotificationWindow(
                "Уже запущено",
                "Экземпляр программы GrayKeeper уже открыт. Проверьте панель задач.")
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ShowInTaskbar = true
            };

            warning.ShowDialog();
            Shutdown();
            return;
        }

        base.OnStartup(e);

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
