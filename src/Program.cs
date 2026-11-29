using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Windows.Forms;

namespace ArcTimers
{
    internal static class Program
    {
        private const string MutexName = @"Local\ArcTimers.SingleInstance.v1";
        private const string ShowEventName = @"Local\ArcTimers.ShowSettings.v1";

        private static bool _errorShown;

        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    SignalExistingInstance();
                    return;
                }

                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += OnThreadException;
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

                bool startHidden = args != null
                    && args.Any(argument => string.Equals(
                        argument,
                        "--tray",
                        StringComparison.OrdinalIgnoreCase));

                try
                {
                    using (var showSignal = new EventWaitHandle(
                               false,
                               EventResetMode.AutoReset,
                               ShowEventName))
                    using (var context = new TrayApp(showSignal))
                    {
                        if (!startHidden || context.FirstRun)
                        {
                            context.ShowSettings();
                        }

                        Application.Run(context);
                    }
                }
                catch (Exception ex)
                {
                    Log.Error("Fatal error.", ex);
                    MessageBox.Show(
                        "ARC Timers could not start." + Environment.NewLine
                        + Environment.NewLine + ex.Message,
                        "ARC Timers",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private static void SignalExistingInstance()
        {
            try
            {
                using (EventWaitHandle signal = EventWaitHandle.OpenExisting(ShowEventName))
                {
                    signal.Set();
                }
            }
            catch (WaitHandleCannotBeOpenedException)
            {
            }
            catch (Exception ex)
            {
                Log.Warn("Could not signal the running ARC Timers instance: " + ex.Message);
            }
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            Log.Error("Unhandled UI error.", e.Exception);
            if (_errorShown)
            {
                return;
            }

            _errorShown = true;
            MessageBox.Show(
                "ARC Timers hit an unexpected problem." + Environment.NewLine
                + "It will keep running. See the log file in %APPDATA%\\ArcTimers for details."
                + Environment.NewLine + Environment.NewLine + e.Exception.Message,
                "ARC Timers",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Log.Error("Fatal background error.", e.ExceptionObject as Exception);
        }
    }
}
