namespace ClassroomGuard.Configuration;

public sealed class GuardOptions
{
    public int PollIntervalMs { get; set; } = 1000;

    public List<BlockRule> Rules { get; set; } = [];

    public List<string> BlockedDomains { get; set; } = [];
}

public sealed class BlockRule
{
    public string Type { get; set; } = "imageName";

    public string Value { get; set; } = "";

    public string? PathContains { get; set; }
}
