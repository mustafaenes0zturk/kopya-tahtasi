using System;
using System.IO;
using System.Reflection;

namespace SmartClipboard
{
    /// <summary>
    /// Manages adding the application to Windows startup
    /// </summary>
    public static class StartupManager
    {
        /// <summary>
        /// Adds the application to Windows startup folder
        /// </summary>
        public static void AddToStartup()
        {
            try
            {
                string startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                string shortcutPath = Path.Combine(startupFolder, "SmartClipboard.lnk");

                // Only create if it doesn't exist
                if (!File.Exists(shortcutPath))
                {
                    string exePath = Assembly.GetExecutingAssembly().Location;
                    
                    // For .NET executables, get the actual exe path
                    if (exePath.EndsWith(".dll"))
                    {
                        exePath = exePath.Replace(".dll", ".exe");
                    }

                    CreateShortcut(shortcutPath, exePath);
                }
            }
            catch
            {
                // Fail silently - startup is optional
            }
        }

        /// <summary>
        /// Creates a Windows shortcut file
        /// </summary>
        private static void CreateShortcut(string shortcutPath, string targetPath)
        {
            try
            {
                // Using IWshRuntimeLibrary would require COM reference
                // Instead, we'll use a simpler approach with PowerShell
                var shell = Type.GetTypeFromProgID("WScript.Shell");
                if (shell != null)
                {
                    dynamic? wsh = Activator.CreateInstance(shell);
                    if (wsh != null)
                    {
                        var shortcut = wsh.CreateShortcut(shortcutPath);
                        shortcut.TargetPath = targetPath;
                        shortcut.WorkingDirectory = Path.GetDirectoryName(targetPath);
                        shortcut.Description = "SmartClipboard - Enhanced clipboard manager";
                        shortcut.Save();
                    }
                }
            }
            catch
            {
                // Fail silently
            }
        }

        /// <summary>
        /// Removes the application from Windows startup
        /// </summary>
        public static void RemoveFromStartup()
        {
            try
            {
                string startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                string shortcutPath = Path.Combine(startupFolder, "SmartClipboard.lnk");

                if (File.Exists(shortcutPath))
                {
                    File.Delete(shortcutPath);
                }
            }
            catch
            {
                // Fail silently
            }
        }
    }
}

