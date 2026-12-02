using ClassroomGuard.Configuration;
using ClassroomGuard.Hosts;
using ClassroomGuard.Security;

namespace ClassroomGuard.Cli;

public static class InstallFlow
{
    public static int Run()
    {
        try
        {
            AclSetup.EnsureDataDir(GuardPaths.DataDir);
            Directory.CreateDirectory(GuardPaths.LogsDir);
            AclSetup.EnsureInstallDir(GuardPaths.InstallDir);

            if (!File.Exists(GuardPaths.ConfigPath))
                File.WriteAllText(GuardPaths.ConfigPath, ConfigDefaults.Json);

            var sourceExe = Environment.ProcessPath
                ?? throw new InvalidOperationException("Не удалось определить путь текущего exe.");
            if (!string.Equals(Path.GetFullPath(sourceExe), Path.GetFullPath(GuardPaths.InstallExe),
                    StringComparison.OrdinalIgnoreCase))
            {
                ServiceControl.StopAndWait();
                File.Copy(sourceExe, GuardPaths.InstallExe, overwrite: true);
            }

            if (ServiceControl.Exists())
            {
                ServiceControl.StopAndWait();
                ServiceControl.RunScChecked("delete", ServiceControl.ServiceName);
                Thread.Sleep(1000);
            }

            ServiceControl.RunScChecked("create", ServiceControl.ServiceName,
                "binPath=", $"\"{GuardPaths.InstallExe}\" --service",
                "start=", "auto", "DisplayName=", "ClassroomGuard");
            ServiceControl.RunScChecked("description", ServiceControl.ServiceName,
                "Ограничение запуска Steam/Яндекса на учебных ПК");
            ServiceControl.RunScChecked("failure", ServiceControl.ServiceName,
                "reset=", "86400", "actions=", "restart/5000/restart/5000/restart/10000");

            var options = ServiceControl.LoadOptions();
            new HostsFileManager().Apply(options.BlockedDomains);

            ServiceControl.StartAndWait();

            Console.WriteLine("Установлено: служба запущена, автозапуск включён, автоперезапуск при сбое настроен.");
            Console.WriteLine($"Конфиг: {GuardPaths.ConfigPath}");
            Console.WriteLine($"Логи:   {GuardPaths.LogsDir}");
            Console.WriteLine("Отключить: --disable | удалить: --uninstall --remove-files");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Ошибка установки: {ex.Message}");
            return 1;
        }
    }
}
