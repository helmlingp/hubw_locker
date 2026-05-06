using System.Diagnostics;
using hubw_locker.ViewModels;

namespace hubw_locker.Services;

public static class RemediationWorkflowService
{
    public static async Task<bool> RunAsync(
        IList<RemediationTask> tasks,
        Action<int>? onTasksCompleted = null,
        string logPrefix = "Remediation")
    {
        for (var i = 0; i < tasks.Count; i++)
        {
            var task = tasks[i];
            if (RemediationTaskStatus.IsSkippableForExecution(task.Status))
                continue;

            task.Status = "Running...";

            try
            {
                await RemediationService.ExecuteAsync(task);
            }
            catch (Exception ex)
            {
                task.Status = $"Error: {ex.Message}";
                Debug.WriteLine($"{logPrefix} task '{task.DisplayName}' failed: {ex}");
            }

            onTasksCompleted?.Invoke(tasks.Count(t => RemediationTaskStatus.IsTerminal(t.Status)));
            Debug.WriteLine($"{logPrefix} task '{task.DisplayName}': {task.Status} ({i + 1}/{tasks.Count})");
        }

        return tasks.All(t => RemediationTaskStatus.IsTerminal(t.Status));
    }
}
