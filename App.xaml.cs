using System;
using System.Windows;
using System.Runtime.InteropServices;

namespace HiveMind
{
    public partial class App : Application
    {
        [DllImport("kernel32.dll")]
        private static extern bool AllocConsole();

        [DllImport("kernel32.dll")]
        private static extern bool FreeConsole();

        protected override void OnStartup(StartupEventArgs e)
        {
            AllocConsole();
            Console.Title = "HIVE-MIND CONSOLE OUTPUT";
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║            HIVE-MIND CONSOLE OUTPUT INITIALIZED              ║");
            Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");
            Console.ResetColor();
            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            FreeConsole();
            base.OnExit(e);
        }
    }
}
