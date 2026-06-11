using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Infrastructure.Stabilization;
using FluentAssertions;
using System.IO.Compression;

namespace AITranslateStudio.Tests.Stabilization;

public sealed class FileSystemStabilizationServiceTests
{
    [Fact]
    public async Task CreateSnapshotAsync_Should_ZipProjectFilesAndSkipBackups()
    {
        var root = CreateProjectRoot();

        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "project.json"), "{}");
            await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"), "chapter");
            var service = new FileSystemProjectSnapshotService();

            var snapshot = await service.CreateSnapshotAsync(CreateWorkspace(root));

            snapshot.FileCount.Should().BeGreaterThan(1);
            File.Exists(snapshot.SnapshotPath).Should().BeTrue();
            using var archive = ZipFile.OpenRead(snapshot.SnapshotPath);
            archive.GetEntry("project.json").Should().NotBeNull();
            archive.GetEntry("source/chapters/0001.txt").Should().NotBeNull();
            archive.Entries.Should().NotContain(entry => entry.FullName.Contains("work/backups", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task CrashRecovery_Should_ReportPreviousCrashUntilCleanShutdown()
    {
        var root = CreateProjectRoot();
        var markerPath = Path.Combine(root, "session.marker.json");
        var first = new FileSystemCrashRecoveryService(markerPath);

        var firstState = await first.MarkApplicationStartAsync();
        var secondState = await new FileSystemCrashRecoveryService(markerPath).MarkApplicationStartAsync();
        await new FileSystemCrashRecoveryService(markerPath).MarkCleanShutdownAsync();
        var cleanState = await new FileSystemCrashRecoveryService(markerPath).MarkApplicationStartAsync();

        firstState.PreviousSessionCrashed.Should().BeFalse();
        secondState.PreviousSessionCrashed.Should().BeTrue();
        cleanState.PreviousSessionCrashed.Should().BeFalse();
    }

    [Fact]
    public async Task LoadRecentLogsAsync_Should_ReadProjectLogs()
    {
        var root = CreateProjectRoot();

        try
        {
            var logPath = Path.Combine(root, "logs", "jobs.log");
            await File.WriteAllTextAsync(logPath, "job log line");
            var service = new FileSystemAppLogService();

            var logs = await service.LoadRecentLogsAsync(CreateWorkspace(root));

            logs.Should().Contain(log => log.DisplayName == "jobs.log" && log.Text.Contains("job log line", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static ProjectWorkspace CreateWorkspace(string root)
    {
        return new ProjectWorkspace(root, new ProjectMetadata { Title = "Stabilization Test" });
    }

    private static string CreateProjectRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "Stabilization.ntproj");
        Directory.CreateDirectory(Path.Combine(root, "source", "chapters"));
        Directory.CreateDirectory(Path.Combine(root, "logs"));
        Directory.CreateDirectory(Path.Combine(root, "work"));
        return root;
    }
}
