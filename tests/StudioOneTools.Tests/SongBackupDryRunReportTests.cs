using StudioOneTools.Core.Models;

namespace StudioOneTools.Tests;

public sealed class SongBackupDryRunReportTests
{
    private static readonly DateTime GeneratedAt = new(2026, 11, 18, 17, 32, 0);

    [Fact]
    public void BuildMarkdown_ShouldDescribeTheRunTheSummaryTableAndTheFiles()
    {
        var markdown = SongBackupDryRunReport.BuildMarkdown(CreatePlan(), includeUnusedFiles: true, GeneratedAt);

        Assert.StartsWith("# Song Backup: Dry Run Report\n", markdown);
        Assert.Contains("> Dry run: nothing was copied.", markdown);
        Assert.Contains("- **Generated:** 2026-11-18 17:32\n", markdown);
        Assert.Contains("- **Backup location:** `D:\\bk`\n", markdown);
        Assert.Contains("- **Unused audio takes:** included\n", markdown);
        Assert.Contains("- **Songs checked:** 3\n", markdown);

        Assert.Contains("6 files in 2 songs would be copied (4 new, 2 updated).\n", markdown);
        Assert.Contains("| Folder Name | Sub Folder Count | Master Files? | Mix Down Files? | Total File Count |\n", markdown);
        Assert.Contains("| Alpha | 2 | No | Yes | 4 |\n", markdown);
        Assert.Contains("| Bravo | 1 | Yes | No | 2 |\n", markdown);
        Assert.Contains("| Charlie | 0 | No | No | 0 |\n", markdown);
        Assert.Contains("| **Total** | | | | **6** |\n", markdown);

        Assert.Contains("### Alpha\n\n- **Source:** `C:\\src\\Alpha`\n- **Destination:** `D:\\bk\\Alpha`\n\n**Files to copy (4):**\n\n", markdown);
        Assert.Contains("- `Alpha.song` — updated\n", markdown);
        Assert.Contains("- `Media/kick.wav` — new\n", markdown);
        Assert.Contains("- `Media/kick take 2.wav` — new (unused take)\n", markdown);
        Assert.Contains("- `Master/Bravo.wav` — new\n", markdown);
        Assert.Contains("### Nothing to copy\n\n- Charlie\n", markdown);
    }

    [Fact]
    public void BuildMarkdown_ShouldLeaveOutUnusedTakesWhenTheyAreExcluded()
    {
        var markdown = SongBackupDryRunReport.BuildMarkdown(CreatePlan(), includeUnusedFiles: false, GeneratedAt);

        Assert.Contains("- **Unused audio takes:** excluded\n", markdown);
        Assert.Contains("5 files in 2 songs would be copied (3 new, 2 updated).\n", markdown);
        Assert.Contains("| Alpha | 2 | No | Yes | 3 |\n", markdown);
        Assert.DoesNotContain("kick take 2.wav", markdown);
        Assert.Contains("- `Media/kick.wav` — new\n", markdown);
    }

    [Fact]
    public void BuildMarkdown_ShouldEndEveryLineWithLineFeedOnly()
    {
        var markdown = SongBackupDryRunReport.BuildMarkdown(CreatePlan(), includeUnusedFiles: true, GeneratedAt);

        Assert.DoesNotContain('\r', markdown);
        Assert.EndsWith("\n", markdown);
    }

    [Fact]
    public void BuildMarkdown_ShouldKeepSpecialCharactersFromBreakingTheMarkdown()
    {
        var plan = new SongBackupPlan
        {
            BackupRootPath = "D:\\bk",
            Folders =
            [
                Folder("A|B", [Entry(Path.Combine("Media", "weird`name.wav"), isNew: true)]),
            ],
        };

        var markdown = SongBackupDryRunReport.BuildMarkdown(plan, includeUnusedFiles: true, GeneratedAt);

        Assert.Contains("| A\\|B | 1 | No | No | 1 |\n", markdown);   // a bare pipe would end the table cell
        Assert.Contains("- `` Media/weird`name.wav `` — new\n", markdown);
    }

    [Fact]
    public void BuildMarkdown_ShouldSayThereIsNothingToDoWhenNoSongIsChecked()
    {
        var plan = new SongBackupPlan { BackupRootPath = "D:\\bk", Folders = [] };

        var markdown = SongBackupDryRunReport.BuildMarkdown(plan, includeUnusedFiles: true, GeneratedAt);

        Assert.Contains("No files would be copied.\n", markdown);
        Assert.DoesNotContain("| Folder Name", markdown);
        Assert.DoesNotContain("## Files", markdown);
    }

    [Fact]
    public void BuildMarkdown_ShouldListAnAlreadyUpToDateSongWithoutAFileSection()
    {
        var plan = new SongBackupPlan { BackupRootPath = "D:\\bk", Folders = [Folder("Charlie", [])] };

        var markdown = SongBackupDryRunReport.BuildMarkdown(plan, includeUnusedFiles: true, GeneratedAt);

        Assert.Contains("No files would be copied.\n", markdown);
        Assert.Contains("| Charlie | 0 | No | No | 0 |\n", markdown);
        Assert.Contains("### Nothing to copy\n\n- Charlie\n", markdown);
        Assert.DoesNotContain("**Source:**", markdown);
    }

    [Fact]
    public void BuildSummary_ShouldUseSingularWordsForOneFileInOneSong()
    {
        var plan = new SongBackupPlan { BackupRootPath = "D:\\bk", Folders = [Folder("Solo", [Entry("Solo.song", isNew: true)])] };

        var summary = SongBackupDryRunReport.BuildSummary([plan.Folders[0].Summarize(includeUnusedFiles: true)]);

        Assert.Equal("1 file in 1 song would be copied (1 new, 0 updated).", summary);
    }

    [Fact]
    public void SuggestFileName_ShouldIncludeTheDateAndTimeWithoutCharactersFileNamesCannotHold()
    {
        var name = SongBackupDryRunReport.SuggestFileName(GeneratedAt);

        Assert.Equal("Song Backup Dry Run 2026-11-18 1732.md", name);
        Assert.Empty(name.Intersect(Path.GetInvalidFileNameChars()));
    }

    // Alpha: 4 files (3 new), subfolders Media + Mixdown, one unused take.
    // Bravo: 2 files (1 new), subfolder Master.  Charlie: already up to date.
    private static SongBackupPlan CreatePlan() => new()
    {
        BackupRootPath = "D:\\bk",
        Folders =
        [
            Folder("Alpha",
            [
                Entry("Alpha.song", isNew: false),
                Entry(Path.Combine("Media", "kick.wav"), isNew: true),
                Entry(Path.Combine("Media", "kick take 2.wav"), isNew: true, isUnusedAudio: true),
                Entry(Path.Combine("Mixdown", "Alpha.wav"), isNew: true),
            ]),
            Folder("Bravo",
            [
                Entry("Bravo.song", isNew: false),
                Entry(Path.Combine("Master", "Bravo.wav"), isNew: true),
            ]),
            Folder("Charlie", []),
        ],
    };

    private static SongBackupPlanFolder Folder(string name, SongBackupFile[] files) => new()
    {
        SourceFolderPath      = $"C:\\src\\{name}",
        DestinationFolderPath = $"D:\\bk\\{name}",
        FolderName            = name,
        FilesToCopy           = files,
    };

    private static SongBackupFile Entry(string relativePath, bool isNew, bool isUnusedAudio = false) => new()
    {
        SourcePath      = relativePath,
        DestinationPath = relativePath,
        RelativePath    = relativePath,
        IsNew           = isNew,
        IsUnusedAudio   = isUnusedAudio,
    };
}
