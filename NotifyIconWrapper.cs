using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Reflection;

namespace SmartClipboard
{
    /// <summary>
    /// Wrapper for system tray icon functionality
    /// </summary>
    public class NotifyIconWrapper : IDisposable
    {
        private readonly NotifyIcon _notifyIcon;

        /// <summary>
        /// Event fired when user requests to show clipboard
        /// </summary>
        public event Action? ShowClipboardRequested;

        /// <summary>
        /// Event fired when user requests to exit the application
        /// </summary>
        public event Action? ExitRequested;

        public NotifyIconWrapper()
        {
            _notifyIcon = new NotifyIcon
            {
                Icon = GetApplicationIcon(),
                Visible = true,
                Text = "Kopya Tahtası - Ctrl+Shift+V ile kopya tahtasını görüntüleyebilirsiniz"
            };

            // Create context menu
            var contextMenu = new ContextMenuStrip();
            
            var showItem = new ToolStripMenuItem("Kopya Tahtasını Görüntüle (Ctrl+Shift+V)");
            showItem.Click += (s, e) => ShowClipboardRequested?.Invoke();
            showItem.Font = new Font(showItem.Font, FontStyle.Bold);
            contextMenu.Items.Add(showItem);

            contextMenu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem("Çıkış");
            exitItem.Click += (s, e) => ExitRequested?.Invoke();
            contextMenu.Items.Add(exitItem);

            _notifyIcon.ContextMenuStrip = contextMenu;

            // Double-click to show clipboard
            _notifyIcon.DoubleClick += (s, e) => ShowClipboardRequested?.Invoke();

            // Show notification on startup
            _notifyIcon.ShowBalloonTip(2000, "Kopya Tahtası", 
                "Kopya Tahtası çalışıyor. Ctrl+Shift+V ile kopya tahtasını görüntüleyebilirsiniz.", 
                ToolTipIcon.Info);
        }

        /// <summary>
        /// Gets the application icon or creates a default one
        /// </summary>
        private Icon GetApplicationIcon()
        {
            try
            {
                // Try to load icon from file
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icon.ico");
                if (File.Exists(iconPath))
                {
                    return new Icon(iconPath);
                }

                // Try to load from assembly
                var assembly = Assembly.GetExecutingAssembly();
                var iconStream = assembly.GetManifestResourceStream("SmartClipboard.icon.ico");
                if (iconStream != null)
                {
                    return new Icon(iconStream);
                }
            }
            catch { }

            // Create a simple default icon
            return CreateDefaultIcon();
        }

        /// <summary>
        /// Creates a simple default icon with "SC" text
        /// </summary>
        private Icon CreateDefaultIcon()
        {
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(74, 144, 226)); // Blue background
                g.DrawString("SC", new Font("Arial", 12, FontStyle.Bold), 
                    Brushes.White, new PointF(2, 8));
            }
            return Icon.FromHandle(bmp.GetHicon());
        }

        /// <summary>
        /// Cleanup
        /// </summary>
        public void Dispose()
        {
            _notifyIcon?.Dispose();
        }
    }
}

