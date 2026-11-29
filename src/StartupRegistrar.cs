using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ArcTimers
{
    internal static class StartupRegistrar
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "ArcTimers";

        private static string ExpectedCommand
        {
            get { return "\"" + Application.ExecutablePath + "\" --tray"; }
        }

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    var value = key.GetValue(ValueName) as string;
                    return string.Equals(value, ExpectedCommand, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
            {
                if (key == null)
                {
                    throw new InvalidOperationException(
                        "The Windows startup registry key could not be opened.");
                }

                if (enabled)
                {
                    key.SetValue(ValueName, ExpectedCommand, RegistryValueKind.String);
                }
                else
                {
                    key.DeleteValue(ValueName, false);
                }
            }
        }
    }
}
