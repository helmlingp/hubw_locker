using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using Microsoft.Win32.TaskScheduler;

namespace hubw_locker.Services;

public static class ScheduledTaskService
{
    private const string TaskName = "hubw_locker - 24h Launch";
    private const string LockStartupTaskName = "hubw_locker - Lock Startup";
    private const string OfflineIntervalTaskName = "hubw_locker - Offline Interval";
    private const string TaskAuthor = "hubw_locker";
    private const string TaskDescription = "Ensures hubw_locker is launched at least once every 24 hours.";
    private const string RegistryFlagName = "ScheduledTaskCreated";
    private static readonly string exePath = Environment.ProcessPath ?? string.Empty;

    public static void EnsureDailyLaunchTask()
    {
        try
        {
            if (TaskExists(TaskName))
            {
                return;
            }

            CreateTask(runNow: false, repeatint: 24);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error ensuring scheduled task: {ex.Message}");
        }
    }

    public static void EnsureLockStartupTask()
    {
        try
        {
            // Always create/update to ensure the task definition stays aligned
            // (for example, switching from per-user to any-user logon trigger).
            CreateLockStartupTask();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error ensuring lock startup task: {ex.Message}");
        }
    }

    public static void RemoveLockStartupTask()
    {
        try
        {
            DeleteTask(LockStartupTaskName);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error removing lock startup task: {ex.Message}");
        }
    }

    public static void EnsureOfflineIntervalTask(int offlineMaxDays)
    {
        try
        {
            var effectiveDays = offlineMaxDays <= 0 ? 1 : offlineMaxDays;
            var repeatHours = effectiveDays * 24;
            var cappedRepeatHours = Math.Clamp(repeatHours, 1, short.MaxValue);

            // Create/update this task each time to ensure interval stays aligned with config.
            CreateTask(
                taskname: TaskName,
                taskargs: "",
                repeatint: (short)cappedRepeatHours,
                runNow: false);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error ensuring offline interval task: {ex.Message}");
        }
    }

    /// <summary>
    /// Create Task Scheduler Task to run hubw_locker as SYSTEM
    /// </summary>
    /// <param name="taskname"></param>
    /// <param name="filename"></param>
    /// <param name="taskargs"></param>
    /// <param name="repeatint"></param>
    /// <param name="runNow"></param>
    public static void CreateTask(string taskname = TaskName, string? filename = null, string taskargs = "", short repeatint = 24, bool runNow = true)
    {
        //Delete Task if exists
        DeleteTask(taskname: taskname);

        string filePath = "";
        filename ??= exePath;
        if (!string.IsNullOrWhiteSpace(filename))
        {
            filePath = filename;
        }

        string taskName = taskname ?? TaskName;

        if (filePath != string.Empty && File.Exists(path: filePath))
        {
            TaskService ts = new TaskService();
            TaskDefinition td = ts.NewTask();
            var currentUser = WindowsIdentity.GetCurrent()?.Name ?? $"{Environment.UserDomainName}\\{Environment.UserName}";

            //Prevent Task Queuing if device on battery
            td.Settings.StopIfGoingOnBatteries = false;
            td.Settings.DisallowStartIfOnBatteries = false;
            td.Settings.MultipleInstances = TaskInstancesPolicy.IgnoreNew;

            //Task parameters
            td.RegistrationInfo.Author = TaskAuthor;
            td.RegistrationInfo.Description = taskname ?? TaskDescription;
            DateTime dt = DateTime.UtcNow;
            DateTime newTime = dt.Add(value: TimeSpan.FromMinutes(value: 0));
            var repeatHours = repeatint <= 0 ? 24 : repeatint;
            TimeTrigger nowTrigger = new TimeTrigger(startBoundary: newTime)
            {
                Repetition = new RepetitionPattern(
                    interval: TimeSpan.FromHours(repeatHours),
                    duration: TimeSpan.FromDays(3650))
            };
            td.Triggers.Add(unboundTrigger: nowTrigger);

            ExecAction action = new ExecAction(path: filePath, arguments: taskargs, workingDirectory: null);
            td.Actions.Add(action: action);

            // Set the task definition to run as the current logged-in user with elevated privileges.
            td.Principal.UserId = currentUser;
            td.Principal.LogonType = TaskLogonType.InteractiveToken;
            td.Principal.RunLevel = TaskRunLevel.Highest;

            //Register Task in Task Scheduler and run it immediately if not repeating
            if (!runNow)
            {
                ts.RootFolder.RegisterTaskDefinition(path: taskName, definition: td, createType: TaskCreation.CreateOrUpdate, userId: currentUser, password: null, logonType: TaskLogonType.InteractiveToken);
            }
            else
            {
                ts.RootFolder.RegisterTaskDefinition(path: taskName, definition: td, createType: TaskCreation.CreateOrUpdate, userId: currentUser, password: null, logonType: TaskLogonType.InteractiveToken).Run();
            }
        }
    }

    /// <summary>
    /// Find and delete task
    /// </summary>
    /// <param name="taskname"></param>
    public static void DeleteTask(string taskname) //change this to public static Task????
    {
        TaskService? ts = new TaskService();
        var task = ts.RootFolder.GetTasks().FirstOrDefault(a => string.Equals(a.Name, taskname, StringComparison.OrdinalIgnoreCase));
        if (task != null)
        {
            task.Stop();
            ts.RootFolder.DeleteTask(taskname);
        }
    }

    private static void CreateLockStartupTask()
    {
        string filePath = exePath;
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return;
        }

        using TaskService ts = new TaskService();
        TaskDefinition td = ts.NewTask();
        var currentUser = WindowsIdentity.GetCurrent()?.Name ?? $"{Environment.UserDomainName}\\{Environment.UserName}";

        //Prevent Task Queuing if device on battery
        td.Settings.StopIfGoingOnBatteries = false;
        td.Settings.DisallowStartIfOnBatteries = false;
        td.Settings.MultipleInstances = TaskInstancesPolicy.IgnoreNew;

        //Task parameters
        td.RegistrationInfo.Author = TaskAuthor;
        td.RegistrationInfo.Description = "Launch hubw_locker in lock mode at startup and logon.";

        td.Triggers.Add(new BootTrigger());
        // No UserId => trigger on logon for any user.
        td.Triggers.Add(new LogonTrigger());

        td.Actions.Add(new ExecAction(filePath, "--lock", null));

        td.Principal.LogonType = TaskLogonType.InteractiveToken;
        td.Principal.RunLevel = TaskRunLevel.Highest;

        ts.RootFolder.RegisterTaskDefinition(
            path: LockStartupTaskName,
            definition: td,
            createType: TaskCreation.CreateOrUpdate,
            userId: null,
            password: null,
            logonType: TaskLogonType.InteractiveToken).Run();
    }

    private static bool TaskExists(string taskname)
    {
        using TaskService ts = new TaskService();
        return ts.RootFolder.GetTasks().Any(task => string.Equals(task.Name, taskname, StringComparison.OrdinalIgnoreCase));
    }

}
