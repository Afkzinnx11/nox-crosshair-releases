using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyProduct("NOX Crosshair Pro")]
[assembly: AssemblyTitle("NOX Crosshair Pro")]
[assembly: AssemblyDescription("Overlay de mira customiz\u00e1vel para jogos de PC")]
[assembly: AssemblyConfiguration("Release")]
[assembly: AssemblyCompany("NOX")]
[assembly: AssemblyCopyright("Copyright \u00a9 2026 NOX")]
[assembly: AssemblyTrademark("NOX Crosshair Pro")]
[assembly: AssemblyVersion(NOXCrosshairPro.AppBranding.Version + ".0.0")]
[assembly: AssemblyFileVersion(NOXCrosshairPro.AppBranding.Version + ".0.0")]
[assembly: AssemblyInformationalVersion(NOXCrosshairPro.AppBranding.Version)]
[assembly: ComVisible(false)]

namespace NOXCrosshairPro
{
    internal static class AppBranding
    {
        public const string AppName = "NOX Crosshair Pro";
        public const string ShortName = "NOX";
        public const string Version = "3.1";
        public const string MutexName = "NOXCrosshairPro_SingleInstance_Mutex";
        public const string RegistryRunKey = "NOXCrosshairPro";
        public const string ConfigFileName = "nox_pro_config.ini";
    }
}
