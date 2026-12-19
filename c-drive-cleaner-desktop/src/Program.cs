using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;

namespace CDriveCleaner
{
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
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
