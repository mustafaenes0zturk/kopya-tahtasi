using System.Windows;
using System.Windows.Forms;
using Application = System.Windows.Application;

namespace SmartClipboard
{
    /// <summary>
    /// Main application class handling startup, tray icon, and lifecycle
    /// </summary>
    public partial class App : Application
    {
        private NotifyIconWrapper? _notifyIcon;
        private ClipboardManager? _clipboardManager;
        private MainWindow? _mainWindow;

        /// <summary>
        /// Called when the application starts
        /// </summary>
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            // Don't show main window on startup - we run in background
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            // Initialize clipboard manager
            _clipboardManager = new ClipboardManager();
            _clipboardManager.HotkeyPressed += OnHotkeyPressed;

            // Initialize tray icon
            _notifyIcon = new NotifyIconWrapper();
            _notifyIcon.ShowClipboardRequested += OnShowClipboardRequested;
            _notifyIcon.ExitRequested += OnExitRequested;

            // Add to Windows startup
            StartupManager.AddToStartup();
        }

        /// <summary>
        /// Shows the clipboard popup window
        /// </summary>
        private void OnShowClipboardRequested()
        {
            ShowClipboardWindow();
        }

        /// <summary>
        /// Called when the global hotkey (Ctrl+Shift+V) is pressed
        /// </summary>
        private void OnHotkeyPressed()
        {
            ShowClipboardWindow();
        }

        /// <summary>
        /// Displays the clipboard history window at cursor position
        /// </summary>
        private void ShowClipboardWindow()
        {
            Dispatcher.Invoke(() =>
            {
                if (_mainWindow == null || !_mainWindow.IsLoaded)
                {
                    _mainWindow = new MainWindow(_clipboardManager!);
                    _mainWindow.Closed += (s, e) => _mainWindow = null;
                }

                // Position window near cursor
                var cursorPos = System.Windows.Forms.Cursor.Position;
                _mainWindow.Left = cursorPos.X - 200;
                _mainWindow.Top = cursorPos.Y + 20;

                _mainWindow.Show();
                _mainWindow.Activate();
                _mainWindow.Focus();
            });
        }

        /// <summary>
        /// Called when user requests to exit the application
        /// </summary>
        private void OnExitRequested()
        {
            _clipboardManager?.Dispose();
            _notifyIcon?.Dispose();
            Shutdown();
        }

        /// <summary>
        /// Cleanup when application exits
        /// </summary>
        private void Application_Exit(object sender, ExitEventArgs e)
        {
            _clipboardManager?.Dispose();
            _notifyIcon?.Dispose();
        }
    }
}

