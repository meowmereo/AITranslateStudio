using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Stabilization;
using AITranslateStudio.Core.Stabilization;
using System.Text;

namespace AITranslateStudio.Infrastructure.Stabilization;

public sealed class FileSystemAppLogService : IAppLogService
{
    private const int MaxCharactersPerLog = 12000;

    public async Task<IReadOnlyList<AppLogResult>> LoadRecentLogsAsync(ProjectWorkspace? workspace, CancellationToken cancellationToken = default)
    {
        var logFiles = new List<string>();
        var appLogRoot = Path.Combine(AppContext.BaseDirectory, "logs");

        if (Directory.Exists(appLogRoot))
        {
            logFiles.AddRange(Directory.EnumerateFiles(appLogRoot, "*.log"));
        }

        if (workspace is not null)
        {
            var projectLogRoot = Path.Combine(workspace.RootPath, "logs");
            if (Directory.Exists(projectLogRoot))
            {
                logFiles.AddRange(Directory.EnumerateFiles(projectLogRoot, "*.log"));
            }
        }

        var results = new List<AppLogResult>();
        foreach (var logPath in logFiles.Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(File.GetLastWriteTimeUtc).Take(8))
        {
            cancellationToken.ThrowIfCancellationRequested();
            results.Add(new AppLogResult { DisplayName = Path.GetFileName(logPath), Path = logPath, Text = await ReadTailAsync(logPath, cancellationToken).ConfigureAwait(false) });
        }

        return results;
    }

    private static async Task<string> ReadTailAsync(string path, CancellationToken cancellationToken)
    {
        var text = await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        return text.Length <= MaxCharactersPerLog ? text : text[^MaxCharactersPerLog..];
    }
}
