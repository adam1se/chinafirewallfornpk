using System.Diagnostics;
using System.ServiceProcess;
using System.Text.Json;
using ClassroomGuard.Configuration;
using ClassroomGuard.Hosts;

namespace ClassroomGuard.Cli;

public static class ServiceControl
{
    public const string ServiceName = "ClassroomGuard";

    public static (int ExitCode, string Output) RunSc(params string[] args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "sc.exe",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
        p.WaitForExit();
        return (p.ExitCode, output.Trim());
    }

    public static void RunScChecked(params string[] args)
    {
        var (code, output) = RunSc(args);
        if (code != 0)
            throw new InvalidOperationException($"sc.exe {string.Join(' ', args)} → код {code}: {output}");
    }

    public static bool Exists()
    {
        using var sc = new ServiceController(ServiceName);
        try { _ = sc.Status; return true; }
        catch (InvalidOperationException) { return false; }
    }

    public static void StopAndWait()
    {
        using var sc = new ServiceController(ServiceName);
        try
        {
            if (sc.Status == ServiceControllerStatus.Stopped) return;
            if (sc.Status != ServiceControllerStatus.StopPending) sc.Stop();
            sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
        }
        catch (InvalidOperationException) { }
        catch (System.ServiceProcess.TimeoutException)
        {
            throw new InvalidOperationException("Служба не остановилась за 20 секунд.");
        }
    }

    public static void StartAndWait()
    {
        using var sc = new ServiceController(ServiceName);
        if (sc.Status == ServiceControllerStatus.Running) return;
        sc.Start();
        sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20));
    }

    public static GuardOptions LoadOptions()
    {
        var json = File.ReadAllText(GuardPaths.ConfigPath);
        return JsonSerializer.Deserialize<GuardOptions>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Конфиг пуст или повреждён.");
    }

    public static int Disable()
    {
        try
        {
            new HostsFileManager().Remove();
            if (Exists())
            {
                StopAndWait();
                RunScChecked("config", ServiceName, "start=", "demand");
                Console.WriteLine("Отключено: служба остановлена, автозапуск выключен, hosts-блок снят.");
                Console.WriteLine("Включить обратно: ClassroomGuard.exe --enable");
            }
            else Console.WriteLine("Служба не установлена.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Ошибка: {ex.Message}");
            return 1;
        }
    }

    public static int Enable()
    {
        try
        {
            if (!Exists())
            {
                Console.Error.WriteLine("Служба не установлена. Сначала выполните --install.");
                return 1;
            }
            RunScChecked("config", ServiceName, "start=", "auto");
            StartAndWait();
            Console.WriteLine("Включено: служба запущена, автозапуск включён (hosts-блок применяется службой).");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Ошибка: {ex.Message}");
            return 1;
        }
    }

    public static int Status()
    {
        Console.WriteLine($"Служба: {ServiceName}");
        using (var sc = new ServiceController(ServiceName))
        {
            try
            {
                Console.WriteLine($"  Состояние:   {sc.Status}");
                Console.WriteLine($"  Тип запуска: {sc.StartType}");
            }
            catch (InvalidOperationException)
            {
                Console.WriteLine("  не установлена");
            }
        }

        var hosts = new HostsFileManager();
        Console.WriteLine($"  Hosts-блок:  {(hosts.IsBlockPresent() ? "активен" : "нет")}");

        if (File.Exists(GuardPaths.ConfigPath))
        {
            try
            {
                var o = LoadOptions();
                Console.WriteLine($"  Конфиг:      {GuardPaths.ConfigPath} (правил: {o.Rules.Count}, доменов: {o.BlockedDomains.Count})");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  Конфиг:      повреждён — {ex.Message}");
            }
        }
        else Console.WriteLine($"  Конфиг:      не найден ({GuardPaths.ConfigPath})");

        Console.WriteLine($"  Логи:        {GuardPaths.LogsDir}");
        return 0;
    }
}
