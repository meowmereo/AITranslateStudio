using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Stabilization;
using AITranslateStudio.Core.Stabilization;
using System.IO.Compression;

namespace AITranslateStudio.Infrastructure.Stabilization;

public sealed class FileSystemProjectSnapshotService : IProjectSnapshotService
{
    public async Task<ProjectSnapshotResult> CreateSnapshotAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
    {
        var backupRoot = Path.Combine(workspace.RootPath, "work", "backups");
        Directory.CreateDirectory(backupRoot);
        var snapshotPath = Path.Combine(backupRoot, $"snapshot-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.zip");
        var projectRoot = Path.GetFullPath(workspace.RootPath);
        var backupFullPath = Path.GetFullPath(backupRoot);
        var fileCount = 0;
        long byteCount = 0;

        using var archive = ZipFile.Open(snapshotPath, ZipArchiveMode.Create);

        foreach (var filePath in Directory.EnumerateFiles(projectRoot, "*", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var fullPath = Path.GetFullPath(filePath);

            if (fullPath.StartsWith(backupFullPath, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var relativePath = Path.GetRelativePath(projectRoot, fullPath).Replace('\\', '/');
            archive.CreateEntryFromFile(fullPath, relativePath, CompressionLevel.Optimal);
            fileCount++;
            byteCount += new FileInfo(fullPath).Length;
        }

        await AppendRecoveryLogAsync(workspace, $"Snapshot created. File={snapshotPath} Files={fileCount}", cancellationToken).ConfigureAwait(false);
        return new ProjectSnapshotResult { SnapshotPath = snapshotPath, FileCount = fileCount, ByteCount = byteCount };
    }

    private static async Task AppendRecoveryLogAsync(ProjectWorkspace workspace, string message, CancellationToken cancellationToken)
    {
        var logPath = Path.Combine(workspace.RootPath, "logs", "recovery.log");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        await File.AppendAllTextAsync(logPath, $"{DateTimeOffset.UtcNow:O} {message}{Environment.NewLine}", cancellationToken).ConfigureAwait(false);
    }
}
