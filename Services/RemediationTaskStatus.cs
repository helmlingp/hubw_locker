namespace hubw_locker.Services;

public static class RemediationTaskStatus
{
    public static bool IsRunning(string status) =>
        string.Equals(status, "Running...", StringComparison.Ordinal);

    public static bool IsCompletedLike(string status) =>
        string.Equals(status, "Opened", StringComparison.Ordinal) ||
        string.Equals(status, "Up to date", StringComparison.Ordinal) ||
        status.StartsWith("Completed", StringComparison.Ordinal);

    public static bool IsFailedLike(string status) =>
        status.StartsWith("Failed", StringComparison.Ordinal) ||
        status.StartsWith("Error", StringComparison.Ordinal);

    public static bool IsSkipped(string status) =>
        status.StartsWith("Skipped", StringComparison.Ordinal);

    public static bool IsTerminal(string status) =>
        IsCompletedLike(status) || IsFailedLike(status) || IsSkipped(status);

    public static bool IsSkippableForExecution(string status) =>
        IsCompletedLike(status);
}
