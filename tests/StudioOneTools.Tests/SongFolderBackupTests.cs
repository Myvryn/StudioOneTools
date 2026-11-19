using StudioOneTools.StudioOne.Services;

namespace StudioOneTools.Tests;

public sealed class SongFolderBackupTests
{
    [Fact]
    public async Task PlanBackupAsync_ShouldNotWriteAnythingToTheBackupLocation()
    {
        // A dry run is a plan plus a listing, so planning must be strictly read-only.
        using var project = CreateProjectWithUnusedTake();
        var backupRoot    = project.GetArchiveFilePath("Backup");
        var backup        = new SongFolderBackup(new StudioOneSongAnalyzer());

        var plan = await backup.PlanBackupAsync([project.ProjectFolderPath], backupRoot);

        Assert.True(plan.TotalFilesToCopy > 0);
        Assert.False(Directory.Exists(backupRoot));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetFilesToCopy_ShouldListExactlyTheFilesARealBackupCopies(bool includeUnusedFiles)
    {
        using var project = CreateProjectWithUnusedTake();
        var backupRoot    = project.GetArchiveFilePath("Backup");
        var backup        = new SongFolderBackup(new StudioOneSongAnalyzer());

        var plan   = await backup.PlanBackupAsync([project.ProjectFolderPath], backupRoot);
        var listed = plan.Folders
            .SelectMany(folder => folder.GetFilesToCopy(includeUnusedFiles))
            .Select(file => file.DestinationPath)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var result = await backup.ExecuteBackupAsync(plan, includeUnusedFiles);

        var copied = Directory.EnumerateFiles(backupRoot, "*", SearchOption.AllDirectories)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        Assert.Empty(result.Errors);
        Assert.Equal(listed.Length, result.FilesCopied);
        Assert.Equal(listed, copied);
    }

    [Fact]
    public async Task GetFilesToCopy_ShouldOmitUnusedTakesOnlyWhenToldTo()
    {
        using var project = CreateProjectWithUnusedTake();
        var backup        = new SongFolderBackup(new StudioOneSongAnalyzer());

        var plan   = await backup.PlanBackupAsync([project.ProjectFolderPath], project.GetArchiveFilePath("Backup"));
        var folder = Assert.Single(plan.Folders);

        var withUnused    = folder.GetFilesToCopy(includeUnusedFiles: true).Select(f => f.RelativePath).ToArray();
        var withoutUnused = folder.GetFilesToCopy(includeUnusedFiles: false).Select(f => f.RelativePath).ToArray();

        Assert.Contains(Path.Combine("Media", "unused.wav"), withUnused);
        Assert.DoesNotContain(Path.Combine("Media", "unused.wav"), withoutUnused);
        Assert.Contains(Path.Combine("Media", "used.wav"), withoutUnused);
        Assert.Equal(folder.FileCount, withUnused.Length);
        Assert.Equal(folder.FileCountExcludingUnused, withoutUnused.Length);
    }

    [Fact]
    public async Task PlanBackupAsync_ShouldOnlyListNewOrChangedFilesOnTheNextRun()
    {
        using var project = CreateProjectWithUnusedTake();
        var backupRoot    = project.GetArchiveFilePath("Backup");
        var backup        = new SongFolderBackup(new StudioOneSongAnalyzer());

        var firstPlan = await backup.PlanBackupAsync([project.ProjectFolderPath], backupRoot);
        await backup.ExecuteBackupAsync(firstPlan, includeUnusedFiles: true);

        // Touch one source file so it is newer than its backed-up copy, and add a brand new one.
        var changedPath = Path.Combine(project.ProjectFolderPath, "notes.txt");
        File.SetLastWriteTimeUtc(changedPath, DateTime.UtcNow.AddMinutes(5));
        project.WriteProjectFile("extra.txt", "extra");

        var secondPlan = await backup.PlanBackupAsync([project.ProjectFolderPath], backupRoot);
        var files      = Assert.Single(secondPlan.Folders).FilesToCopy.ToDictionary(f => f.RelativePath);

        Assert.Equal(2, files.Count);
        Assert.False(files["notes.txt"].IsNew);
        Assert.True(files["extra.txt"].IsNew);
    }

    [Fact]
    public async Task Summarize_ShouldCountFilesAndSubFoldersAndFlagMixdownButNotANestedMasterFolder()
    {
        using var project = CreateProjectWithUnusedTake();

        project.WriteProjectFile(@"Mixdown\mix.wav", "mixdown");
        project.WriteProjectFile(@"Media\Deep\take.txt", "deep");
        project.WriteProjectFile(@"Media\Master\not-the-master.txt", "nested");

        var backup = new SongFolderBackup(new StudioOneSongAnalyzer());
        var plan   = await backup.PlanBackupAsync([project.ProjectFolderPath], project.GetArchiveFilePath("Backup"));
        var folder = Assert.Single(plan.Folders);

        var summary = folder.Summarize(includeUnusedFiles: true);

        Assert.Equal("Project", summary.FolderName);
        Assert.Equal(7, summary.TotalFileCount);       // .song, used, unused, notes, mix, deep, nested master
        Assert.Equal(7, summary.NewFileCount);
        Assert.Equal(4, summary.SubFolderCount);       // Media, Media/Deep, Media/Master, Mixdown
        Assert.True(summary.HasMixdownFiles);
        Assert.False(summary.HasMasterFiles);          // only a top-level Master folder counts
    }

    [Fact]
    public async Task Summarize_ShouldRecognizeATopLevelMasterFolderRegardlessOfCase()
    {
        using var project = CreateProjectWithUnusedTake();

        project.WriteProjectFile(@"master\final.wav", "master");

        var backup = new SongFolderBackup(new StudioOneSongAnalyzer());
        var plan   = await backup.PlanBackupAsync([project.ProjectFolderPath], project.GetArchiveFilePath("Backup"));

        var summary = Assert.Single(plan.Folders).Summarize(includeUnusedFiles: true);

        Assert.True(summary.HasMasterFiles);
        Assert.False(summary.HasMixdownFiles);
    }

    [Fact]
    public async Task Summarize_ShouldLeaveOutUnusedTakesWhenToldTo()
    {
        using var project = CreateProjectWithUnusedTake();

        var backup = new SongFolderBackup(new StudioOneSongAnalyzer());
        var plan   = await backup.PlanBackupAsync([project.ProjectFolderPath], project.GetArchiveFilePath("Backup"));
        var folder = Assert.Single(plan.Folders);

        var withUnused    = folder.Summarize(includeUnusedFiles: true);
        var withoutUnused = folder.Summarize(includeUnusedFiles: false);

        Assert.Equal(4, withUnused.TotalFileCount);    // .song, used, unused, notes
        Assert.Equal(3, withoutUnused.TotalFileCount);
        Assert.Equal(1, withoutUnused.SubFolderCount); // Media still has the used take
    }

    [Fact]
    public async Task Summarize_ShouldReportNothingForAFolderThatIsAlreadyBackedUp()
    {
        using var project = CreateProjectWithUnusedTake();
        var backupRoot    = project.GetArchiveFilePath("Backup");
        var backup        = new SongFolderBackup(new StudioOneSongAnalyzer());

        var firstPlan = await backup.PlanBackupAsync([project.ProjectFolderPath], backupRoot);
        await backup.ExecuteBackupAsync(firstPlan, includeUnusedFiles: true);

        var secondPlan = await backup.PlanBackupAsync([project.ProjectFolderPath], backupRoot);
        var summary    = Assert.Single(secondPlan.Folders).Summarize(includeUnusedFiles: true);

        Assert.Equal(0, summary.TotalFileCount);
        Assert.Equal(0, summary.SubFolderCount);
        Assert.False(summary.HasMasterFiles);
        Assert.False(summary.HasMixdownFiles);
    }

    private static TestSongProject CreateProjectWithUnusedTake()
    {
        var project = TestSongProject.Create();

        project.WriteMediaFile(@"Media\used.wav", "used");
        project.WriteMediaFile(@"Media\unused.wav", "unused");
        project.WriteProjectFile("notes.txt", "notes");
        project.WriteSongArchive(
            usedAudioClipIds: ["{USED-CLIP}"],
            mediaPoolEntries:
            [
                TestSongProject.MediaPoolEntry.Create("{USED-CLIP}",   @"Media\used.wav",   1),
                TestSongProject.MediaPoolEntry.Create("{UNUSED-CLIP}", @"Media\unused.wav", 0),
            ]);

        return project;
    }
}
