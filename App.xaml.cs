using System;
using System.Linq;
using System.Windows;
using PowerOffFix.Services;
using PowerOffFix.ViewModels;

namespace PowerOffFix
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            if (e.Args != null && e.Args.Length > 0)
            {
                RunCli(e.Args);
                Shutdown();
                return;
            }
            base.OnStartup(e);
        }

        private static void RunCli(string[] args)
        {
            var service = new PowerFixService();
            switch (args[0].ToLowerInvariant())
            {
                case "--fix":
                    foreach (var line in service.ApplyAllFixes(args.Any(a => a.Equals("--remove-lab", StringComparison.OrdinalIgnoreCase))))
                        Console.WriteLine(line);
                    break;
                case "--shutdown":
                    service.ForceShutdown(0);
                    break;
                case "--fix-shutdown":
                    foreach (var line in service.ApplyAllFixes(true)) Console.WriteLine(line);
                    service.ForceShutdown(5);
                    break;
            }
        }
    }
}