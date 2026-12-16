// Version metadata for the optional 1.4.0 shortcut in an ATV installation.
using System.Reflection;
[assembly: AssemblyTitle("StoryCoop ATV")]
[assembly: AssemblyProduct("StoryCoop")]
#if RELEASE141
[assembly: AssemblyVersion("1.4.1.0")]
[assembly: AssemblyFileVersion("1.4.1.0")]
#else
[assembly: AssemblyVersion("1.4.0.0")]
[assembly: AssemblyFileVersion("1.4.0.0")]
#endif
internal static class OldLauncher { static void Main(){} }
