using System.Globalization;
using System.Text;

namespace StudioOneTools.Core.Models;

/// <summary>
/// Builds the text of a Song Backup dry run: the one-line summary and the full Markdown report.
/// Both UIs use this, so what they show and save can't drift apart.
/// </summary>
public static class SongBackupDryRunReport
{
    #region Public Methods

    /// <summary>
    /// One sentence describing the outcome, e.g. "12 files in 3 songs would be copied (8 new, 4 updated)."
    /// </summary>
    public static string BuildSummary(IReadOnlyCollection<SongBackupFolderSummary> folders)
    {
        ArgumentNullException.ThrowIfNull(folders);

        var totalFiles = folders.Sum(f => f.TotalFileCount);

        if (totalFiles == 0)
        {
            return "No files would be copied.";
        }

        var songs       = folders.Count(f => f.TotalFileCount > 0);
        var newCount    = folders.Sum(f => f.NewFileCount);
        var updateCount = totalFiles - newCount;
        var fileWord    = totalFiles == 1 ? "file" : "files";
        var songWord    = songs == 1 ? "song" : "songs";

        return $"{totalFiles:N0} {fileWord} in {songs:N0} {songWord} would be copied " +
               $"({newCount:N0} new, {updateCount:N0} updated).";
    }

    /// <summary>The name offered when saving the report, e.g. "Song Backup Dry Run 2026-11-18 1732.md".</summary>
    public static string SuggestFileName(DateTime generatedAt) =>
        $"Song Backup Dry Run {generatedAt.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture)}.md";

    /// <summary>
    /// The full report as Markdown: what was checked, a per-song summary table, and the files
    /// each song would copy. Lines end in "\n" so the file reads the same on every platform.
    /// </summary>
    public static string BuildMarkdown(SongBackupPlan plan, bool includeUnusedFiles, DateTime generatedAt)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var summaries = plan.Folders.Select(f => f.Summarize(includeUnusedFiles)).ToArray();
        var builder   = new StringBuilder();

        builder.Append("# Song Backup: Dry Run Report\n\n");
        builder.Append("> Dry run: nothing was copied. This lists what a real backup would copy.\n\n");

        builder.Append($"- **Generated:** {generatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}\n");
        builder.Append($"- **Backup location:** {Code(plan.BackupRootPath)}\n");
        builder.Append($"- **Unused audio takes:** {(includeUnusedFiles ? "included" : "excluded")}\n");
        builder.Append($"- **Songs checked:** {plan.Folders.Count:N0}\n\n");

        AppendSummary(builder, summaries);
        AppendFiles(builder, plan, includeUnusedFiles);

        return builder.ToString();
    }

    #endregion

    #region Private Methods

    private static void AppendSummary(StringBuilder builder, SongBackupFolderSummary[] summaries)
    {
        builder.Append("## Summary\n\n");
        builder.Append(BuildSummary(summaries)).Append("\n\n");

        if (summaries.Length == 0)
        {
            return;
        }

        builder.Append("| Folder Name | Sub Folder Count | Master Files? | Mix Down Files? | Total File Count |\n");
        builder.Append("|---|---:|---|---|---:|\n");

        foreach (var summary in summaries)
        {
            builder.Append($"| {EscapeCell(summary.FolderName)} | {summary.SubFolderCount:N0} | " +
                           $"{YesNo(summary.HasMasterFiles)} | {YesNo(summary.HasMixdownFiles)} | " +
                           $"{summary.TotalFileCount:N0} |\n");
        }

        builder.Append($"| **Total** | | | | **{summaries.Sum(s => s.TotalFileCount):N0}** |\n\n");
    }

    private static void AppendFiles(StringBuilder builder, SongBackupPlan plan, bool includeUnusedFiles)
    {
        var withFiles = new List<(SongBackupPlanFolder Folder, List<SongBackupFile> Files)>();
        var upToDate  = new List<string>();

        foreach (var folder in plan.Folders)
        {
            var files = folder.GetFilesToCopy(includeUnusedFiles)
                .OrderBy(f => f.RelativePath, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (files.Count == 0)
            {
                upToDate.Add(folder.FolderName);
            }
            else
            {
                withFiles.Add((folder, files));
            }
        }

        if (withFiles.Count == 0 && upToDate.Count == 0)
        {
            return;
        }

        builder.Append("## Files\n\n");

        foreach (var (folder, files) in withFiles)
        {
            builder.Append($"### {folder.FolderName}\n\n");
            builder.Append($"- **Source:** {Code(folder.SourceFolderPath)}\n");
            builder.Append($"- **Destination:** {Code(folder.DestinationFolderPath)}\n\n");
            builder.Append($"**Files to copy ({files.Count:N0}):**\n\n");

            foreach (var file in files)
            {
                var path   = file.RelativePath.Replace(Path.DirectorySeparatorChar, '/');
                var status = file.IsNew ? "new" : "updated";
                var unused = file.IsUnusedAudio ? " (unused take)" : string.Empty;

                builder.Append($"- {Code(path)} — {status}{unused}\n");
            }

            builder.Append('\n');
        }

        if (upToDate.Count > 0)
        {
            builder.Append("### Nothing to copy\n\n");

            foreach (var name in upToDate)
            {
                builder.Append($"- {name}\n");
            }

            builder.Append('\n');
        }
    }

    private static string YesNo(bool value) => value ? "Yes" : "No";

    // A pipe would end the table cell early.
    private static string EscapeCell(string text) => text.Replace("|", "\\|");

    // Inline code, using a wider fence when the text itself contains a backtick.
    private static string Code(string text) =>
        text.Contains('`') ? $"`` {text} ``" : $"`{text}`";

    #endregion
}
