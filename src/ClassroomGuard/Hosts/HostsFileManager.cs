namespace ClassroomGuard.Hosts;

public sealed class HostsFileManager
{
    public const string BeginMarker = "# ClassroomGuard BEGIN";
    public const string EndMarker = "# ClassroomGuard END";

    private readonly string _hostsPath;

    public HostsFileManager() : this(GuardPaths.HostsPath) { }

    public HostsFileManager(string hostsPath) => _hostsPath = hostsPath;

    public void Apply(IReadOnlyList<string> domains)
    {
        var text = File.Exists(_hostsPath) ? File.ReadAllText(_hostsPath) : "";
        var block = domains.Count == 0
            ? ""
            : BeginMarker + Environment.NewLine
              + string.Join(Environment.NewLine, domains.Select(d => "0.0.0.0 " + d.Trim())) + Environment.NewLine
              + EndMarker + Environment.NewLine;

        var updated = ReplaceBlock(text, block);
        if (updated == text) return;

        var tmp = _hostsPath + ".cgtmp";
        File.WriteAllText(tmp, updated);
        if (File.Exists(_hostsPath)) File.Replace(tmp, _hostsPath, null);
        else File.Move(tmp, _hostsPath);
    }

    public void Remove() => Apply([]);

    public bool IsBlockPresent() =>
        File.Exists(_hostsPath) && File.ReadAllText(_hostsPath).Contains(BeginMarker, StringComparison.Ordinal);

    private static string ReplaceBlock(string text, string block)
    {
        var b = text.IndexOf(BeginMarker, StringComparison.Ordinal);
        if (b >= 0)
        {
            var e = text.IndexOf(EndMarker, b, StringComparison.Ordinal);
            var end = e >= 0 ? e + EndMarker.Length : text.Length;
            while (end < text.Length && text[end] != '\n') end++;
            if (end < text.Length) end++;
            text = text[..b] + text[end..];
        }

        if (block.Length == 0) return text;
        if (text.Length > 0 && !text.EndsWith('\n')) text += Environment.NewLine;
        return text + block;
    }
}
