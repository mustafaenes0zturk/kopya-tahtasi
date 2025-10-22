using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SmartClipboard
{
    /// <summary>
    /// Manages clipboard monitoring and global hotkey registration
    /// </summary>
    public class ClipboardManager : IDisposable
    {
        // Win32 API imports for clipboard monitoring
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool AddClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

        // Win32 API imports for global hotkey
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        // Hotkey modifiers
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint VK_V = 0x56;
        private const int HOTKEY_ID = 9000;

        // Clipboard message
        private const int WM_CLIPBOARDUPDATE = 0x031D;
        private const int WM_HOTKEY = 0x0312;

        private readonly ObservableCollection<ClipboardItem> _clipboardHistory;
        private HwndSource? _hwndSource;
        private readonly DispatcherTimer _clipboardCheckTimer;
        private string _lastClipboardText = string.Empty;
        private object? _lastClipboardData = null;

        /// <summary>
        /// Event fired when the global hotkey is pressed
        /// </summary>
        public event Action? HotkeyPressed;

        /// <summary>
        /// Gets the clipboard history (latest items first)
        /// </summary>
        public ObservableCollection<ClipboardItem> ClipboardHistory => _clipboardHistory;

        public ClipboardManager()
        {
            _clipboardHistory = new ObservableCollection<ClipboardItem>();

            // Create a hidden window to receive clipboard notifications
            CreateMessageWindow();

            // Backup timer to check clipboard (in case AddClipboardFormatListener fails)
            _clipboardCheckTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };
            _clipboardCheckTimer.Tick += ClipboardCheckTimer_Tick;
            _clipboardCheckTimer.Start();
        }

        /// <summary>
        /// Creates a hidden window to receive Win32 messages
        /// </summary>
        private void CreateMessageWindow()
        {
            // Create a hidden window for receiving messages
            var parameters = new HwndSourceParameters("SmartClipboardMessageWindow")
            {
                Width = 0,
                Height = 0,
                WindowStyle = 0
            };

            _hwndSource = new HwndSource(parameters);
            _hwndSource.AddHook(WndProc);

            // Register for clipboard updates
            AddClipboardFormatListener(_hwndSource.Handle);

            // Register global hotkey (Ctrl+Shift+V)
            RegisterHotKey(_hwndSource.Handle, HOTKEY_ID, MOD_CONTROL | MOD_SHIFT, VK_V);
        }

        /// <summary>
        /// Window procedure to handle clipboard and hotkey messages
        /// </summary>
        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_CLIPBOARDUPDATE)
            {
                OnClipboardChanged();
                handled = true;
            }
            else if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                HotkeyPressed?.Invoke();
                handled = true;
            }

            return IntPtr.Zero;
        }

        /// <summary>
        /// Backup timer to check clipboard periodically
        /// </summary>
        private void ClipboardCheckTimer_Tick(object? sender, EventArgs e)
        {
            OnClipboardChanged();
        }

        /// <summary>
        /// Called when clipboard content changes
        /// </summary>
        private void OnClipboardChanged()
        {
            try
            {
                ClipboardItem? newItem = null;

                // Check for image data
                if (Clipboard.ContainsImage())
                {
                    var image = Clipboard.GetImage();
                    if (image != null)
                    {
                        // Avoid duplicate images
                        if (_lastClipboardData == null || !ReferenceEquals(_lastClipboardData, image))
                        {
                            _lastClipboardData = image;
                            _lastClipboardText = string.Empty;

                            newItem = new ClipboardItem
                            {
                                Type = ClipboardItemType.Image,
                                Image = image,
                                Timestamp = DateTime.Now,
                                Text = "[Görsel]"
                            };
                        }
                    }
                }
                // Check for file list
                else if (Clipboard.ContainsFileDropList())
                {
                    var files = Clipboard.GetFileDropList();
                    if (files != null && files.Count > 0)
                    {
                        var fileList = files.Cast<string>().ToList();
                        var filesText = string.Join("|", fileList);

                        if (filesText != _lastClipboardText)
                        {
                            _lastClipboardText = filesText;
                            _lastClipboardData = null;

                            var fileNames = fileList.Select(f => Path.GetFileName(f)).ToList();
                            var displayText = fileList.Count == 1 
                                ? $"📁 {fileNames[0]}" 
                                : $"📁 {fileList.Count} dosya";

                            newItem = new ClipboardItem
                            {
                                Type = ClipboardItemType.Files,
                                Files = fileList,
                                Timestamp = DateTime.Now,
                                Text = displayText
                            };
                        }
                    }
                }
                // Check for text data
                else if (Clipboard.ContainsText())
                {
                    string text = Clipboard.GetText();

                    // Avoid duplicates and empty strings
                    if (!string.IsNullOrWhiteSpace(text) && text != _lastClipboardText)
                    {
                        _lastClipboardText = text;
                        _lastClipboardData = null;

                        newItem = new ClipboardItem
                        {
                            Type = ClipboardItemType.Text,
                            Text = text,
                            Timestamp = DateTime.Now
                        };
                    }
                }

                // Add new item to history
                if (newItem != null)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        // Add at the beginning
                        _clipboardHistory.Insert(0, newItem);

                        // Keep only last 50 items
                        while (_clipboardHistory.Count > 50)
                        {
                            _clipboardHistory.RemoveAt(_clipboardHistory.Count - 1);
                        }
                    });
                }
            }
            catch
            {
                // Clipboard access can fail if another app is using it
            }
        }

        /// <summary>
        /// Removes an item from clipboard history
        /// </summary>
        public void RemoveItem(ClipboardItem item)
        {
            _clipboardHistory.Remove(item);
        }

        /// <summary>
        /// Cleanup resources
        /// </summary>
        public void Dispose()
        {
            _clipboardCheckTimer?.Stop();

            if (_hwndSource != null)
            {
                RemoveClipboardFormatListener(_hwndSource.Handle);
                UnregisterHotKey(_hwndSource.Handle, HOTKEY_ID);
                _hwndSource.RemoveHook(WndProc);
                _hwndSource.Dispose();
            }
        }
    }

    /// <summary>
    /// Type of clipboard item
    /// </summary>
    public enum ClipboardItemType
    {
        Text,
        Image,
        Files
    }

    /// <summary>
    /// Represents a clipboard history item
    /// </summary>
    public class ClipboardItem
    {
        public ClipboardItemType Type { get; set; } = ClipboardItemType.Text;
        public string Text { get; set; } = string.Empty;
        public BitmapSource? Image { get; set; }
        public List<string>? Files { get; set; }
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Returns a preview of the text (truncated for display)
        /// </summary>
        public string Preview
        {
            get
            {
                if (Type == ClipboardItemType.Image)
                    return "🖼️ Görsel";
                if (Type == ClipboardItemType.Files)
                    return Text;
                
                if (Text.Length <= 100)
                    return Text;
                return Text.Substring(0, 100) + "...";
            }
        }

        /// <summary>
        /// Returns formatted timestamp
        /// </summary>
        public string TimeAgo
        {
            get
            {
                var diff = DateTime.Now - Timestamp;
                if (diff.TotalMinutes < 1)
                    return "şimdi";
                if (diff.TotalMinutes < 60)
                    return $"{(int)diff.TotalMinutes} dakika önce";
                if (diff.TotalHours < 24)
                    return $"{(int)diff.TotalHours} saat önce";
                return Timestamp.ToString("MM/dd HH:mm");
            }
        }
    }
}

