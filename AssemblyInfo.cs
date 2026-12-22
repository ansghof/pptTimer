using System.Reflection;
using System.Runtime.InteropServices;

// DLLs fuer DllImport nur aus System32 laden (nicht aus dem Ordner der EXE, z. B. "Downloads")
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

// Datei-Eigenschaften der EXE (Explorer: Rechtsklick > Eigenschaften > Details)
[assembly: AssemblyTitle("PptTimer")]
[assembly: AssemblyProduct("PptTimer")]
[assembly: AssemblyDescription("Timer und Countdown als Overlay fuer PowerPoint-Praesentationen")]
[assembly: AssemblyCompany("Ansgar Hoffmann")]
[assembly: AssemblyCopyright("Copyright (C) 2026 Ansgar Hoffmann - MIT")]
[assembly: AssemblyVersion("1.3.1.0")]
[assembly: AssemblyFileVersion("1.3.1.0")]
[assembly: AssemblyInformationalVersion("1.3.1")]
