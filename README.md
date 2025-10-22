# SmartClipboard

A modern Windows WPF clipboard manager that runs in the system tray and provides quick access to clipboard history.

## 🎯 Features

- **Background Operation**: Runs silently in the system tray
- **Clipboard Monitoring**: Automatically captures all text copied with Ctrl+C
- **Quick Access**: Press `Ctrl+Shift+V` to instantly view clipboard history
- **One-Click Paste**: Click any item to paste it into the active window
- **History Management**: Delete individual items with the trash button
- **Auto-Start**: Automatically starts with Windows
- **Modern UI**: Clean, rounded corners, smooth animations, and light theme

## 🚀 Quick Start

### Prerequisites
- Windows 10 or 11
- .NET 8 SDK

### Build and Run

1. **Build the project:**
   ```powershell
   dotnet build
   ```

2. **Run the application:**
   ```powershell
   dotnet run
   ```

3. **Publish for distribution:**
   ```powershell
   dotnet publish -c Release -r win-x64 --self-contained
   ```

## 🎮 Usage

### Keyboard Shortcuts
- **Ctrl+Shift+V**: Show clipboard history popup

### System Tray
- **Double-click icon**: Show clipboard history
- **Right-click icon**: Access context menu
  - Show Clipboard
  - Exit

### Clipboard History Window
- **Click item**: Paste to active window
- **🗑 button**: Delete item from history
- **✕ button**: Close window
- **Click outside**: Auto-close window

## 📁 Project Structure

```
SmartClipboard/
├── SmartClipboard.csproj      # Project configuration
├── App.xaml                    # Application resources and styles
├── App.xaml.cs                 # Application startup and lifecycle
├── MainWindow.xaml             # Popup UI design
├── MainWindow.xaml.cs          # Popup UI logic
├── ClipboardManager.cs         # Clipboard monitoring and hotkey handling
├── NotifyIconWrapper.cs        # System tray icon management
├── StartupManager.cs           # Windows startup integration
├── app.manifest                # Windows application manifest
└── README.md                   # This file
```

## 🔧 Technical Details

### Architecture

#### App.xaml.cs
- Entry point of the application
- Manages application lifecycle
- Coordinates between tray icon, clipboard manager, and UI

#### ClipboardManager.cs
- Monitors clipboard changes using Win32 API (`AddClipboardFormatListener`)
- Registers global hotkey (Ctrl+Shift+V) using `RegisterHotKey`
- Maintains clipboard history in `ObservableCollection<ClipboardItem>`
- Limits history to 50 items
- Removes duplicates automatically

#### NotifyIconWrapper.cs
- Creates and manages system tray icon
- Implements context menu with actions
- Shows notification on startup
- Handles user interactions

#### MainWindow.xaml/cs
- Displays clipboard history in a modern popup
- Positioned near cursor when opened
- Auto-hides when losing focus
- Smooth entrance animations
- Handles paste operation by simulating Ctrl+V

#### StartupManager.cs
- Adds shortcut to Windows Startup folder
- Ensures application starts with Windows

### Key Technologies
- **WPF (Windows Presentation Foundation)**: Modern UI framework
- **Win32 API**: Clipboard monitoring and global hotkeys
- **System.Windows.Forms.NotifyIcon**: System tray functionality
- **.NET 8**: Latest .NET framework

## 🎨 UI/UX Features

- **Modern Design**: Rounded corners, clean typography
- **Smooth Animations**: Fade-in and slide-down effects
- **Responsive**: Auto-adjusts to content
- **User-Friendly**: Clear visual feedback on interactions
- **Light Theme**: Easy on the eyes
- **Tooltips**: Helpful hints for buttons

## 📝 Code Comments

The codebase includes extensive XML documentation comments explaining:
- Purpose of each class and method
- Parameter descriptions
- Return value explanations
- Usage examples where relevant

## ⚙️ Configuration

### Clipboard History Limit
Maximum 50 items (configurable in `ClipboardManager.cs`, line ~150):
```csharp
// Keep only last 50 items
while (_clipboardHistory.Count > 50)
{
    _clipboardHistory.RemoveAt(_clipboardHistory.Count - 1);
}
```

### Hotkey Combination
Currently set to Ctrl+Shift+V (configurable in `ClipboardManager.cs`, lines ~17-19):
```csharp
private const uint MOD_CONTROL = 0x0002;
private const uint MOD_SHIFT = 0x0004;
private const uint VK_V = 0x56;
```

## 🛡️ Security & Privacy

- All clipboard data is stored only in memory (RAM)
- No data is sent to external servers
- History is cleared when application exits
- Only text clipboard data is captured (no images or files)

## 🐛 Troubleshooting

### Hotkey not working
- Ensure no other application is using Ctrl+Shift+V
- Try restarting the application

### Tray icon not showing
- Check Windows notification area settings
- Ensure the app is running (check Task Manager)

### Not starting with Windows
- Check if shortcut exists in:
  `C:\Users\[YourName]\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup`

## 📄 License

This project is open source and available for personal and commercial use.

## 🙏 Acknowledgments

Built with .NET 8 and WPF, leveraging Windows APIs for seamless integration with the operating system.

