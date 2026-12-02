using System.Security.AccessControl;
using System.Security.Principal;

namespace ClassroomGuard.Security;

public static class AclSetup
{
    private static readonly SecurityIdentifier SystemSid = new("S-1-5-18");
    private static readonly SecurityIdentifier AdminsSid = new("S-1-5-32-544");
    private static readonly SecurityIdentifier UsersSid = new("S-1-5-32-545");

    // Конфиг и логи: только SYSTEM и администраторы. Обычные пользователи не могут
    // ни прочитать, ни изменить, ни удалить данные службы.
    public static void EnsureDataDir(string dir)
    {
        Directory.CreateDirectory(dir);
        var sec = new DirectorySecurity();
        sec.SetAccessRuleProtection(true, false);
        AddFullControl(sec, SystemSid);
        AddFullControl(sec, AdminsSid);
        new DirectoryInfo(dir).SetAccessControl(sec);
    }

    // Каталог установки: администраторы пишут, пользователи только читают/выполняют.
    public static void EnsureInstallDir(string dir)
    {
        Directory.CreateDirectory(dir);
        var sec = new DirectorySecurity();
        sec.SetAccessRuleProtection(true, false);
        AddFullControl(sec, SystemSid);
        AddFullControl(sec, AdminsSid);
        sec.AddAccessRule(new FileSystemAccessRule(UsersSid, FileSystemRights.ReadAndExecute,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
            PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(dir).SetAccessControl(sec);
    }

    private static void AddFullControl(DirectorySecurity sec, SecurityIdentifier sid) =>
        sec.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
            PropagationFlags.None, AccessControlType.Allow));
}
