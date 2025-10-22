using System;
using System.Collections.Specialized;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace SmartClipboard
{
    /// <summary>
    /// Popup window displaying clipboard history
    /// </summary>
    public partial class MainWindow : Window
    {
        // Win32 API for simulating paste
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        private const byte VK_CONTROL = 0x11;
        private const byte VK_V = 0x56;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        private readonly ClipboardManager _clipboardManager;
        private IntPtr _previousWindow;

        public MainWindow(ClipboardManager clipboardManager)
        {
            InitializeComponent();
            _clipboardManager = clipboardManager;

            // Bind clipboard items to the UI
            ClipboardItemsControl.ItemsSource = _clipboardManager.ClipboardHistory;

            // Listen for collection changes to update empty state
            _clipboardManager.ClipboardHistory.CollectionChanged += (s, e) => UpdateEmptyState();
        }

        /// <summary>
        /// Called when window is loaded - apply entrance animation
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Remember the previously active window
            _previousWindow = GetForegroundWindow();

            UpdateEmptyState();
            AnimateEntrance();
        }

        /// <summary>
        /// Updates visibility of empty state message
        /// </summary>
        private void UpdateEmptyState()
        {
            EmptyStatePanel.Visibility = _clipboardManager.ClipboardHistory.Count == 0 
                ? Visibility.Visible 
                : Visibility.Collapsed;
        }

        /// <summary>
        /// Smooth entrance animation
        /// </summary>
        private void AnimateEntrance()
        {
            // Fade in animation
            this.Opacity = 0;
            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200));
            this.BeginAnimation(Window.OpacityProperty, fadeIn);

            // Slide down animation
            var slideDown = new DoubleAnimation(-20, 0, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            var translateTransform = new System.Windows.Media.TranslateTransform();
            this.RenderTransform = translateTransform;
            translateTransform.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, slideDown);
        }

        /// <summary>
        /// Called when user clicks on a clipboard item to paste it
        /// </summary>
        private void ClipboardItem_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.DataContext is ClipboardItem item)
            {
                PasteItem(item);
            }
        }

        /// <summary>
        /// Pastes the selected item into the previously active window
        /// </summary>
        private void PasteItem(ClipboardItem item)
        {
            try
            {
                // Set clipboard to the selected item based on type
                switch (item.Type)
                {
                    case ClipboardItemType.Text:
                        Clipboard.SetText(item.Text);
                        break;

                    case ClipboardItemType.Image:
                        if (item.Image != null)
                        {
                            Clipboard.SetImage(item.Image);
                        }
                        break;

                    case ClipboardItemType.Files:
                        if (item.Files != null && item.Files.Count > 0)
                        {
                            var fileCollection = new StringCollection();
                            foreach (var file in item.Files)
                            {
                                fileCollection.Add(file);
                            }
                            Clipboard.SetFileDropList(fileCollection);
                        }
                        break;
                }

                // Store window reference before hiding
                var previousWin = _previousWindow;

                // Close the window immediately
                this.Close();

                // Use Dispatcher to ensure thread safety
                System.Threading.Tasks.Task.Run(async () =>
                {
                    // Wait a bit for window to close
                    await System.Threading.Tasks.Task.Delay(150);

                    // Restore focus to previous window
                    if (previousWin != IntPtr.Zero)
                    {
                        SetForegroundWindow(previousWin);
                        await System.Threading.Tasks.Task.Delay(100);

                        // Simulate Ctrl+V
                        keybd_event(VK_CONTROL, 0, 0, UIntPtr.Zero);
                        await System.Threading.Tasks.Task.Delay(50);
                        keybd_event(VK_V, 0, 0, UIntPtr.Zero);
                        await System.Threading.Tasks.Task.Delay(50);
                        keybd_event(VK_V, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                        await System.Threading.Tasks.Task.Delay(50);
                        keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                    }
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Yapıştırma başarısız: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Called when delete button is clicked
        /// </summary>
        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true; // Prevent item click event

            if (sender is Button button && button.DataContext is ClipboardItem item)
            {
                _clipboardManager.RemoveItem(item);
            }
        }

        /// <summary>
        /// Called when close button is clicked
        /// </summary>
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// Called when window loses focus - auto-hide disabled for better UX
        /// </summary>
        private void Window_Deactivated(object sender, EventArgs e)
        {
            // Don't auto-hide - let user manually close the window
            // This prevents accidental closing while using the window
        }

        /// <summary>
        /// Allows window to be dragged by clicking on header
        /// </summary>
        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1)
            {
                this.DragMove();
            }
        }
    }
}

