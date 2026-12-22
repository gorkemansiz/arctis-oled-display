using System.Runtime.InteropServices;

// Windows libraries come from System32 only, never from a file placed next to the app.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
