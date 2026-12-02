using System.Diagnostics;
using ClassroomGuard.Configuration;
using ClassroomGuard.Hosts;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClassroomGuard.Watchdog;

public sealed class WatchdogWorker(
    IOptionsMonitor<GuardOptions> options,
    HostsFileManager hosts,
    ILogger<WatchdogWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Служба запущена. Правил: {Rules}, доменов: {Domains}",
            options.CurrentValue.Rules.Count, options.CurrentValue.BlockedDomains.Count);
        SafeApplyHosts(options.CurrentValue);

        using var registration = options.OnChange(o =>
        {
            logger.LogInformation("Конфиг обновлён. Правил: {Rules}, доменов: {Domains}",
                o.Rules.Count, o.BlockedDomains.Count);
            SafeApplyHosts(o);
        });

        while (!stoppingToken.IsCancellationRequested)
        {
            ScanOnce(options.CurrentValue.Rules);
            var delay = Math.Max(200, options.CurrentValue.PollIntervalMs);
            try { await Task.Delay(delay, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }

        logger.LogInformation("Служба останавливается.");
    }

    private void ScanOnce(IReadOnlyList<BlockRule> rules)
    {
        Process[] processes;
        try { processes = Process.GetProcesses(); }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Не удалось получить список процессов");
            return;
        }

        foreach (var p in processes)
        {
            using (p)
            {
                if (p.Id == Environment.ProcessId) continue;

                BlockRule? rule;
                try { rule = ProcessMatcher.Match(p, rules); }
                catch { continue; }
                if (rule is null) continue;

                try
                {
                    var path = ProcessMatcher.TryGetPath(p) ?? "путь недоступен";
                    var pid = p.Id;
                    p.Kill(entireProcessTree: true);
                    logger.LogWarning("Заблокирован запуск: {Rule} (PID {Pid}, {Path})",
                        DescribeRule(rule), pid, path);
                }
                catch (Exception ex)
                {
                    logger.LogDebug(ex, "Не удалось завершить процесс — повтор на следующем цикле");
                }
            }
        }
    }

    private static string DescribeRule(BlockRule rule) =>
        rule.PathContains is null ? rule.Value : $"{rule.Value} [путь содержит \"{rule.PathContains}\"]";

    private void SafeApplyHosts(GuardOptions o)
    {
        try
        {
            hosts.Apply(o.BlockedDomains);
            logger.LogInformation("Hosts-блок применён ({Count} доменов)", o.BlockedDomains.Count);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Не удалось обновить hosts");
        }
    }
}
