using System;
using System.Windows.Forms;

namespace CheatMgr
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length >= 5 && args[0] == "--selftest") { SelfTest.Run(args); return; }
            if (args.Length >= 3 && args[0] == "--fill") { SelfTest.RunFill(args); return; }
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            T.InitScale();
            Application.ThreadException += delegate (object s, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show("程序出错：\r\n" + e.Exception.Message + "\r\n\r\n" + e.Exception.StackTrace, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(args.Length >= 2 && args[0] == "--dialog"
                ? new MainForm { AutoOpenTid = args[1] }
                : new MainForm());
        }
    }
}
