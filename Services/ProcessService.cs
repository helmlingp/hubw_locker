using System.Diagnostics;

namespace hubw_locker.Services;

public static class ProcessService
{
    public sealed record ProcessExecutionResult(
        bool Started,
        int ExitCode,
        string StandardOutput,
        string StandardError,
        string? ExceptionMessage)
    {
        public bool Succeeded => Started && ExitCode == 0 && string.IsNullOrWhiteSpace(ExceptionMessage);

        public string BestMessage()
        {
            if (!string.IsNullOrWhiteSpace(ExceptionMessage))
                return ExceptionMessage;
            if (!string.IsNullOrWhiteSpace(StandardError))
                return StandardError.Trim();
            if (!string.IsNullOrWhiteSpace(StandardOutput))
                return StandardOutput.Trim();
            return "Process execution failed.";
        }
    }

    public static async Task<ProcessExecutionResult> RunAsync(ProcessStartInfo startInfo, CancellationToken cancellationToken = default)
    {
        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return new ProcessExecutionResult(
                    Started: false,
                    ExitCode: -1,
                    StandardOutput: string.Empty,
                    StandardError: string.Empty,
                    ExceptionMessage: "Process could not be started.");
            }

            var outputTask = startInfo.RedirectStandardOutput
                ? process.StandardOutput.ReadToEndAsync(cancellationToken)
                : Task.FromResult(string.Empty);

            var errorTask = startInfo.RedirectStandardError
                ? process.StandardError.ReadToEndAsync(cancellationToken)
                : Task.FromResult(string.Empty);

            await process.WaitForExitAsync(cancellationToken);
            var output = await outputTask;
            var error = await errorTask;

            return new ProcessExecutionResult(
                Started: true,
                ExitCode: process.ExitCode,
                StandardOutput: output,
                StandardError: error,
                ExceptionMessage: null);
        }
        catch (Exception ex)
        {
            return new ProcessExecutionResult(
                Started: false,
                ExitCode: -1,
                StandardOutput: string.Empty,
                StandardError: string.Empty,
                ExceptionMessage: ex.Message);
        }
    }
}
