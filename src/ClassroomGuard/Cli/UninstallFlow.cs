using System.Runtime.InteropServices;
using ClassroomGuard.Hosts;

namespace ClassroomGuard.Cli;

public static class UninstallFlow
{
    public static int Run(bool removeFiles)
    {
        try
        {
            if (ServiceControl.Exists())
            {
                ServiceControl.StopAndWait();
                ServiceControl.RunScChecked("delete", ServiceControl.ServiceName);
                Console.WriteLine("Служба остановлена и удалена.");
            }
            else Console.WriteLine("Служба не установлена.");

            new HostsFileManager().Remove();
            Console.WriteLine("Hosts-блок снят.");

            if (removeFiles)
            {
                DeleteDirWithRetry(GuardPaths.DataDir);
                RemoveInstallDir();
                Console.WriteLine("Файлы удалены.");
            }
            else
            {
                Console.WriteLine($"Файлы оставлены: {GuardPaths.InstallDir} и {GuardPaths.DataDir}");
                Console.WriteLine("Полное удаление: --uninstall --remove-files");
            }
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Ошибка удаления: {ex.Message}");
            return 1;
        }
    }

    private static void RemoveInstallDir()
    {
        if (!Directory.Exists(GuardPaths.InstallDir)) return;

        var running = Environment.ProcessPath;
        if (running is not null && string.Equals(Path.GetFullPath(running),
                Path.GetFullPath(GuardPaths.InstallExe), StringComparison.OrdinalIgnoreCase))
        {
            // Запущенный exe удалить нельзя, но переместить можно; копия в temp удалится при перезагрузке.
            var moved = Path.Combine(Path.GetTempPath(), $"ClassroomGuard.removed.{Environment.ProcessId}.exe");
            File.Move(running, moved);
            DeleteDirWithRetry(GuardPaths.InstallDir);
            MoveFileEx(moved, null, MoveFileDelayUntilReboot);
            Console.WriteLine("Остаток exe в temp будет удалён при перезагрузке.");
        }
        else DeleteDirWithRetry(GuardPaths.InstallDir);
    }

    private static void DeleteDirWithRetry(string dir)
    {
        if (!Directory.Exists(dir)) return;
        for (var i = 0; ; i++)
        {
            try { Directory.Delete(dir, recursive: true); return; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (i >= 5)
                {
                    Console.Error.WriteLine($"Не удалось удалить {dir}: {ex.Message}");
                    return;
                }
                Thread.Sleep(500);
            }
        }
    }

    private const int MoveFileDelayUntilReboot = 0x4;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool MoveFileEx(string lpExistingFileName, string? lpNewFileName, int dwFlags);
}
