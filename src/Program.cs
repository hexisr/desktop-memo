using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace DeskNote
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            try
            {
                Run(args);
            }
            catch (Exception ex)
            {
                try
                {
                    string log = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "crash.log");
                    File.AppendAllText(log,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + ex.ToString() + "\r\n\r\n");
                }
                catch { }
            }
        }

        private static void Run(string[] args)
        {
            Th.Init();

            string first = args.Length > 0 ? args[0] : "";

            if (string.Equals(first, "--make-icon", StringComparison.OrdinalIgnoreCase) && args.Length >= 2)
            {
                IconWriter.Save(args[1]);
                return;
            }

            if (string.Equals(first, "--preview", StringComparison.OrdinalIgnoreCase) && args.Length >= 2)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (WidgetForm f = new WidgetForm(null))
                {
                    f.PreparePreview(args.Length >= 3 &&
                        string.Equals(args[2], "empty", StringComparison.OrdinalIgnoreCase));
                    f.SavePreview(args[1]);
                }
                return;
            }

            bool createdNew;
            EventWaitHandle showEvent = null;
            try
            {
                showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "DeskNote_ShowEvent_7C31A9");
            }
            catch { }

            using (Mutex mutex = new Mutex(true, "DeskNote_SingleInstance_7C31A9", out createdNew))
            {
                if (!createdNew)
                {
                    // 已经有一个实例在后台：唤醒它，而不是静默退出
                    try { if (showEvent != null) showEvent.Set(); } catch { }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    try
                    {
                        MessageBox.Show("程序遇到异常：\r\n" + e.Exception.Message, AppInfo.Title,
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch { }
                };

                foreach (string a in args)
                {
                    if (string.Equals(a, "--enable-autostart", StringComparison.OrdinalIgnoreCase)) Autostart.Set(true);
                    else if (string.Equals(a, "--disable-autostart", StringComparison.OrdinalIgnoreCase)) Autostart.Set(false);
                }

                Application.Run(new WidgetForm(showEvent));
            }
        }
    }
}
