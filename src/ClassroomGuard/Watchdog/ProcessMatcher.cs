using System.ComponentModel;
using System.Diagnostics;
using ClassroomGuard.Configuration;

namespace ClassroomGuard.Watchdog;

public static class ProcessMatcher
{
    public static BlockRule? Match(Process process, IReadOnlyList<BlockRule> rules)
    {
        string name;
        try { name = process.ProcessName; }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { return null; }

        foreach (var rule in rules)
        {
            if (!string.Equals(rule.Type, "imageName", StringComparison.OrdinalIgnoreCase)) continue;

            var ruleName = Path.GetFileNameWithoutExtension(rule.Value);
            if (!string.Equals(name, ruleName, StringComparison.OrdinalIgnoreCase)) continue;

            if (string.IsNullOrEmpty(rule.PathContains)) return rule;

            // Правило с уточнением по пути: если путь не читается — НЕ убиваем (защита от ложных срабатываний).
            var path = TryGetPath(process);
            if (path is not null && path.Contains(rule.PathContains, StringComparison.OrdinalIgnoreCase))
                return rule;
        }

        return null;
    }

    public static string? TryGetPath(Process process)
    {
        try { return process.MainModule?.FileName; }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return null;
        }
    }
}
