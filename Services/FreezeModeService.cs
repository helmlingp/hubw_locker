namespace hubw_locker.Services;

public static class FreezeModeService
{
    private const string FreezeModeEnabledKeyName = "FreezeModeEnabled";
    private static readonly RegistryService registryService = new();

    public static bool IsFreezeModeEnabled()
    {
        var value = registryService.GetRegistryKey(FreezeModeEnabledKeyName);
        return string.Equals(value, "1", StringComparison.Ordinal) ||
               string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
    }

    public static void EnableFreezeMode()
    {
        registryService.SetRegistryKey(FreezeModeEnabledKeyName, "1");
        ScheduledTaskService.EnsureFreezeStartupTask();
    }

    public static void DisableFreezeMode()
    {
        registryService.SetRegistryKey(FreezeModeEnabledKeyName, "0");
        ScheduledTaskService.RemoveFreezeStartupTask();
    }
}