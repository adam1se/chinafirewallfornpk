using System.Text;
using ClassroomGuard;
using ClassroomGuard.Cli;
using ClassroomGuard.Configuration;
using ClassroomGuard.Hosts;
using ClassroomGuard.Logging;
using ClassroomGuard.Watchdog;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

Console.OutputEncoding = Encoding.UTF8;

var verb = args.Length > 0 ? args[0].ToLowerInvariant() : "--help";

switch (verb)
{
    case "--service":
        RunService();
        return 0;
    case "--install":
        if (!AdminCheck.Require()) return 1;
        return InstallFlow.Run();
    case "--uninstall":
        if (!AdminCheck.Require()) return 1;
        return UninstallFlow.Run(args.Contains("--remove-files", StringComparer.OrdinalIgnoreCase));
    case "--disable":
        if (!AdminCheck.Require()) return 1;
        return ServiceControl.Disable();
    case "--enable":
        if (!AdminCheck.Require()) return 1;
        return ServiceControl.Enable();
    case "--status":
        return ServiceControl.Status();
    default:
        PrintHelp();
        return verb is "--help" or "-h" or "/?" ? 0 : 1;
}

static void RunService()
{
    var builder = Host.CreateApplicationBuilder();
    builder.Services.AddWindowsService(o => o.ServiceName = ServiceControl.ServiceName);
    builder.Configuration.Sources.Clear();
    builder.Configuration.AddJsonFile(GuardPaths.ConfigPath, optional: false, reloadOnChange: true);
    builder.Services.Configure<GuardOptions>(builder.Configuration);
    builder.Services.AddSingleton<HostsFileManager>();
    builder.Services.AddHostedService<WatchdogWorker>();
    builder.Logging.ClearProviders();
    builder.Logging.AddProvider(new FileLoggerProvider(GuardPaths.LogsDir));
    builder.Build().Run();
}

static void PrintHelp() => Console.WriteLine("""
ClassroomGuard — ограничитель запуска Steam/Яндекса для учебных ПК.

Использование (кроме --status — от имени администратора):
  ClassroomGuard.exe --install                    установить и запустить службу
  ClassroomGuard.exe --status                   состояние службы и блокировок
  ClassroomGuard.exe --disable                  остановить и отключить автозапуск
  ClassroomGuard.exe --enable                   включить обратно
  ClassroomGuard.exe --uninstall [--remove-files]  удалить службу (и данные)

Конфиг: C:\ProgramData\ClassroomGuard\config.json (применяется на лету)
Логи:   C:\ProgramData\ClassroomGuard\logs\
""");
