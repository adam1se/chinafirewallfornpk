using System.Security.Principal;

namespace ClassroomGuard.Cli;

public static class AdminCheck
{
    public static bool IsAdmin()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static bool Require()
    {
        if (IsAdmin()) return true;
        Console.Error.WriteLine("Требуются права администратора. Запустите терминал «от имени администратора».");
        return false;
    }
}
