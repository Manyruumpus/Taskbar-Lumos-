using System;
using System.Drawing;
using System.Threading;
using System.Windows;
using Forms = System.Windows.Forms;

namespace TaskbarLumos;

public partial class App : System.Windows.Application
{
    private Forms.NotifyIcon? _tray;
    private static Mutex? _mutex;
    private const string AppGuid = "TaskbarLumos-8F6F0AC4-B9A1-45fd-A8CF-72F04E6BDE8F";

    protected override void OnStartup(StartupEventArgs e)
    {
        // ===== SINGLE INSTANCE CHECK =====
        bool createdNew;
        _mutex = new Mutex(true, $"Global\\{AppGuid}", out createdNew);

        if (!createdNew)
        {
            // Another instance is already running
            System.Windows.MessageBox.Show(
                "Taskbar Lumos is already running.\n\nCheck the system tray for the icon.",
                "Already Running",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            
            Shutdown();
            return;
        }

        GC.KeepAlive(_mutex);
        // ===== END SINGLE INSTANCE CHECK =====

        base.OnStartup(e);

        // Create and show MainWindow
        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();

        // Setup tray icon
        _tray = new Forms.NotifyIcon
        {
            Text = "Taskbar Lumos",
            Icon = SystemIcons.Application,
            Visible = true
        };

        var menu = new Forms.ContextMenuStrip();

        var openItem = new Forms.ToolStripMenuItem("Open");
        openItem.Click += (_, _) =>
        {
            Dispatcher.Invoke(() =>
            {
                if (MainWindow != null)
                {
                    MainWindow.Show();
                    MainWindow.WindowState = WindowState.Normal;
                    MainWindow.Activate();
                }
            });
        };

        var settingsItem = new Forms.ToolStripMenuItem("Settings");
        settingsItem.Click += (_, _) =>
        {
            Dispatcher.Invoke(() =>
            {
                if (MainWindow != null)
                {
                    MainWindow.Show();
                    MainWindow.WindowState = WindowState.Normal;
                    MainWindow.Activate();
                    
                    // Navigate to settings page
                    if (MainWindow is MainWindow mw)
                    {
                        mw.NavigateToSettings();
                    }
                }
            });
        };

        var exitItem = new Forms.ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) =>
        {
            Dispatcher.Invoke(() =>
            {
                Properties["ExitRequested"] = true;
                Shutdown();
            });
        };

        menu.Items.Add(openItem);
        menu.Items.Add(settingsItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => openItem.PerformClick();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_tray != null)
        {
            _tray.Visible = false;
            _tray.Dispose();
            _tray = null;
        }

        _mutex?.ReleaseMutex();
        _mutex?.Dispose();

        base.OnExit(e);
    }
}
