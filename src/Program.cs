using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DdnsGoWindows
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length > 0)
            {
                return RunCli(args[0].TrimStart('-', '/').ToLowerInvariant());
            }

            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        private static int RunCli(string action)
        {
            try
            {
                switch (action)
                {
                    case "install": ServiceManager.Deploy(Console.WriteLine); return 0;
                    case "update": ServiceManager.UpdateCore(Console.WriteLine); return 0;
                    case "start": ServiceManager.StartService(Console.WriteLine); return 0;
                    case "stop": ServiceManager.StopService(Console.WriteLine); return 0;
                    case "restart": ServiceManager.RestartService(Console.WriteLine); return 0;
                    case "remove": ServiceManager.RemoveService(false, Console.WriteLine); return 0;
                    case "status":
                        var snap = ServiceManager.GetStatusSnapshot();
                        Console.WriteLine("Arch:    " + ServiceManager.GetArchInfo().Label);
                        Console.WriteLine("Service: " + snap.ServiceState);
                        Console.WriteLine("Core:    " + snap.CoreVersion);
                        Console.WriteLine("NSSM:    " + (snap.NssmExists ? "OK" : "Missing"));
                        Console.WriteLine("Config:  " + (snap.ConfigExists ? "OK" : "Missing"));
                        return 0;
                    default:
                        Console.WriteLine("Usage: DDNS-Go.Windows.exe [--install|--update|--start|--stop|--restart|--status|--remove]");
                        return 1;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] " + ex.Message);
                return 1;
            }
        }
    }
}
