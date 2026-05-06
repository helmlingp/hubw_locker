namespace hubw_locker.Services;

public static class LockModeService
{
    private const string LockModeEnabledKeyName = "LockModeEnabled";

    public static bool IsLockModeEnabled()
    {
        var value = RegistryService.ReadValue(RegistryService.AppKeyPath, LockModeEnabledKeyName);
        return string.Equals(value, "1", StringComparison.Ordinal) ||
               string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
    }

    public static void EnableLockMode()
    {
        RegistryService.WriteValue(LockModeEnabledKeyName, "1");
        ScheduledTaskService.EnsureLockStartupTask();
    }

    public static void DisableLockMode()
    {
        RegistryService.WriteValue(LockModeEnabledKeyName, "0");
        ScheduledTaskService.RemoveLockStartupTask();
    }
}