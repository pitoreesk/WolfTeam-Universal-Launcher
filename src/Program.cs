using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using WolfTeamUniversalLauncher.UI;

[assembly: AssemblyTitle("WolfTeam Universal Launcher")]
[assembly: AssemblyDescription("Unified private server launcher for WolfTeam 2012, 2013, and 2016 TR clients")]
[assembly: AssemblyCompany("Pitoresk")]
[assembly: AssemblyProduct("WolfTeam Universal Launcher")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Pitoresk - MIT License")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: ComVisible(false)]

namespace WolfTeamUniversalLauncher
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
