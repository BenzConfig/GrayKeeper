using GrayKeeper.ViewModels;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace GrayKeeper.Views;

public partial class MainWindow : Window
{
    private CancellationTokenSource? _toastCts;

    private string? _lastExportedFilePath;

    private const uint MONITOR_DEFAULTTONEAREST = 2;

    private const int WM_GETMINMAXINFO = 0x0024;

    [StructLayout(LayoutKind.Sequential)]

    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]

    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]

    private struct MINMAXINFO
    {
        public POINT ptReserved;
        public POINT ptMaxSize;
        public POINT ptMaxPosition;
        public POINT ptMinTrackSize;
        public POINT ptMaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]

    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]

    private static extern IntPtr MonitorFromWindow(
        IntPtr hwnd,
        uint dwFlags);

    [DllImport("user32.dll")]

    private static extern bool GetMonitorInfo(
        IntPtr hMonitor,
        ref MONITORINFO lpmi);

    [DllImport("user32.dll")]

    private static extern void ReleaseCapture();

    [DllImport("user32.dll")]

    private static extern IntPtr SendMessage(
        IntPtr hWnd,
        int Msg,
        IntPtr wParam,
        IntPtr lParam);

    private const int WM_NCLBUTTONDOWN = 0xA1;

    private const int HTCAPTION = 0x2;

    public MainWindow()
    {
        InitializeComponent();

        DataContext = new MainViewModel();
        StateChanged += MainWindow_StateChanged;

        UpdateMaximizeIcon();
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        var source = PresentationSource.FromVisual(this) as HwndSource;

        if (source == null)
            return;

        source.AddHook(WindowProc);
    }

    private IntPtr WindowProc(
        IntPtr hwnd,
        int msg,
        IntPtr wParam,
        IntPtr lParam,
        ref bool handled)
    {
        if (msg == WM_GETMINMAXINFO)
        {
            WmGetMinMaxInfo(hwnd, lParam);
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void WmGetMinMaxInfo(
        IntPtr hwnd,
        IntPtr lParam)
    {
        var mmi = Marshal.PtrToStructure<MINMAXINFO>(lParam);

        IntPtr monitor = MonitorFromWindow(
            hwnd,
            MONITOR_DEFAULTTONEAREST);

        if (monitor != IntPtr.Zero)
        {
            var monitorInfo = new MONITORINFO
            {
                cbSize = Marshal.SizeOf<MONITORINFO>()
            };

            GetMonitorInfo(
                monitor,
                ref monitorInfo);

            RECT workArea = monitorInfo.rcWork;
            RECT monitorArea = monitorInfo.rcMonitor;

            mmi.ptMaxPosition.X =
                workArea.Left - monitorArea.Left;

            mmi.ptMaxPosition.Y =
                workArea.Top - monitorArea.Top;

            mmi.ptMaxSize.X =
                workArea.Right - workArea.Left;

            mmi.ptMaxSize.Y =
                workArea.Bottom - workArea.Top;
        }

        mmi.ptMinTrackSize.X = (int)MinWidth;
        mmi.ptMinTrackSize.Y = (int)MinHeight;

        Marshal.StructureToPtr(
            mmi,
            lParam,
            true);
    }

    private void DashboardPage_Loaded(object sender, RoutedEventArgs e)
    {
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Normal;

            Width = MinWidth;
            Height = MinHeight;

            var workArea = SystemParameters.WorkArea;

            Left = workArea.Left +
                   (workArea.Width - Width) / 2;

            Top = workArea.Top +
                  (workArea.Height - Height) / 2;

            UpdateMaximizeIcon();
        }
        else
        {
            WindowState = WindowState.Maximized;

            UpdateMaximizeIcon();
        }
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        UpdateMaximizeIcon();
    }

    private void UpdateMaximizeIcon()
    {
        MaximizeIcon.Data = Geometry.Parse(
            WindowState == WindowState.Maximized
                ? "M 4.2,1 H 7.8 A 1.2,1.2 0 0 1 9,2.2 V 5.8 A 1.2,1.2 0 0 1 7.8,7 H 4.2 A 1.2,1.2 0 0 1 3,5.8 V 2.2 A 1.2,1.2 0 0 1 4.2,1 Z M 1,3.5 V 7.5 A 1.5,1.5 0 0 0 2.5,9 H 6.5"
                : "M 3,1.5 H 7 A 1.5,1.5 0 0 1 8.5,3 V 7 A 1.5,1.5 0 0 1 7,8.5 H 3 A 1.5,1.5 0 0 1 1.5,7 V 3 A 1.5,1.5 0 0 1 3,1.5 Z");
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;

            return;
        }

        ReleaseCapture();

        SendMessage(
            new WindowInteropHelper(this).Handle,
            WM_NCLBUTTONDOWN,
            (IntPtr)HTCAPTION,
            IntPtr.Zero);
    }

    private void AboutButton_Click(object sender, RoutedEventArgs e)
    {
        var aboutWindow = new AboutWindow
        {
            Owner = Window.GetWindow(this)
        };

        aboutWindow.ShowDialog();
    }

    public async void ShowToast(string title, string message, string? filePath = null)
    {
        _toastCts?.Cancel();
        _toastCts = new CancellationTokenSource();
        var token = _toastCts.Token;

        _lastExportedFilePath = filePath;
        ToastTitle.Text = title;
        ToastMessage.Text = message;
        ExportToast.Visibility = Visibility.Visible;

        SystemSounds.Asterisk.Play();

        var fadeIn = new DoubleAnimation(1, TimeSpan.FromMilliseconds(220))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var slideIn = new DoubleAnimation(0, TimeSpan.FromMilliseconds(220))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        ExportToast.BeginAnimation(OpacityProperty, fadeIn);
        ToastTranslate.BeginAnimation(TranslateTransform.YProperty, slideIn);

        try
        {
            await Task.Delay(4500, token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        HideToast();
    }

    private void HideToast()
    {
        var fadeOut = new DoubleAnimation(0, TimeSpan.FromMilliseconds(220))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        var slideOut = new DoubleAnimation(12, TimeSpan.FromMilliseconds(220))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };

        fadeOut.Completed += (_, _) =>
        {
            if (ExportToast.Opacity == 0)
                ExportToast.Visibility = Visibility.Collapsed;
        };

        ExportToast.BeginAnimation(OpacityProperty, fadeOut);
        ToastTranslate.BeginAnimation(TranslateTransform.YProperty, slideOut);
    }

    private void CloseToastButton_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        _toastCts?.Cancel();
        HideToast();
    }

    private void ExportToast_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_lastExportedFilePath) || !File.Exists(_lastExportedFilePath))
            return;

        Process.Start(new ProcessStartInfo
        {
            FileName = _lastExportedFilePath,
            UseShellExecute = true
        });

        _toastCts?.Cancel();
        HideToast();
    }

}