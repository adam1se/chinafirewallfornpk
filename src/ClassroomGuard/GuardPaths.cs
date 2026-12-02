namespace ClassroomGuard;

public static class GuardPaths
{
    public static string DataDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ClassroomGuard");

    public static string ConfigPath => Path.Combine(DataDir, "config.json");

    public static string LogsDir => Path.Combine(DataDir, "logs");

    public static string InstallDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ClassroomGuard");

    public static string InstallExe => Path.Combine(InstallDir, "ClassroomGuard.exe");

    public static string HostsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.System), "drivers", "etc", "hosts");
}
