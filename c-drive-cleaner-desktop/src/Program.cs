using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Markup;

namespace CDriveCleaner
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = @"Local\CDriveCleaner.SingleInstance.v1";

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [STAThread]
        public static int Main(string[] args)
        {
            bool createdNew;
            using (Mutex instanceMutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    ActivateExistingWindow();
                    return 0;
                }
                try
                {
                    return RunApplication();
                }
                finally
                {
                    try { instanceMutex.ReleaseMutex(); } catch { }
                }
            }
        }

        private static int RunApplication()
        {
            try
            {
                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                app.DispatcherUnhandledException += delegate(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                {
                    WriteStartupLog(e.Exception);
                    e.Handled = false;
                };
                Window window = null;
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("MainWindow.xaml"))
                {
                    if (stream == null) { throw new InvalidOperationException("Embedded UI (MainWindow.xaml) is missing."); }
                    window = (Window)XamlReader.Load(stream);
                }
                MainWindowController controller = new MainWindowController(window);
                app.MainWindow = window;
                window.Show();
                return app.Run();
            }
            catch (Exception ex)
            {
                WriteStartupLog(ex);
                MessageBox.Show(ex.Message, "C 盘清理 · 启动失败", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }

        private static void ActivateExistingWindow()
        {
            try
            {
                string processName = Path.GetFileNameWithoutExtension(Assembly.GetExecutingAssembly().Location);
                foreach (Process process in Process.GetProcessesByName(processName))
                {
                    using (process)
                    {
                        IntPtr handle = process.MainWindowHandle;
                        if (handle != IntPtr.Zero)
                        {
                            ShowWindow(handle, 9); // SW_RESTORE
                            SetForegroundWindow(handle);
                            break;
                        }
                    }
                }
            }
            catch { }
        }

        private static void WriteStartupLog(Exception ex)
        {
            try
            {
                string path = Path.Combine(Path.GetTempPath(), "CDriveCleaner-error.log");
                File.AppendAllText(path, DateTime.Now.ToString("o") + " " + ex.ToString() + "\r\n\r\n");
            }
            catch { }
        }
    }
}
