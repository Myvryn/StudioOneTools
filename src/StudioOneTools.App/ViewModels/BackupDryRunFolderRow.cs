using StudioOneTools.Core.Models;

namespace StudioOneTools.App.ViewModels;

/// <summary>
/// One line of the dry-run results: a song folder and what a real backup would copy from it.
/// </summary>
public sealed class BackupDryRunFolderRow
{
    #region Constructors

    private BackupDryRunFolderRow(SongBackupFolderSummary summary)
    {
        FolderName     = summary.FolderName;
        SubFolderCount = summary.SubFolderCount;
        MasterFiles    = ToYesNo(summary.HasMasterFiles);
        MixdownFiles   = ToYesNo(summary.HasMixdownFiles);
        TotalFileCount = summary.TotalFileCount;
        Summary        = summary;
    }

    #endregion

    #region Properties

    public string FolderName     { get; }

    public int    SubFolderCount { get; }

    /// <summary>"Yes" when Master files would be copied, otherwise "No".</summary>
    public string MasterFiles    { get; }

    /// <summary>"Yes" when Mixdown files would be copied, otherwise "No".</summary>
    public string MixdownFiles   { get; }

    public int    TotalFileCount { get; }

    /// <summary>The underlying numbers; not shown in the list, used for the summary line.</summary>
    public SongBackupFolderSummary Summary { get; }

    #endregion

    #region Public Methods

    /// <summary>One row per song folder in the plan, in plan order, including folders with nothing to copy.</summary>
    public static IReadOnlyList<BackupDryRunFolderRow> Build(SongBackupPlan plan, bool includeUnusedFiles)
    {
        ArgumentNullException.ThrowIfNull(plan);

        return plan.Folders
            .Select(folder => new BackupDryRunFolderRow(folder.Summarize(includeUnusedFiles)))
            .ToArray();
    }

    /// <summary>
    /// One-line outcome of a dry run, e.g. "Dry run complete. 12 files in 3 songs would be copied
    /// (8 new, 4 updated). Nothing was copied."
    /// </summary>
    public static string BuildSummary(IReadOnlyList<BackupDryRunFolderRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var summary = SongBackupDryRunReport.BuildSummary(rows.Select(r => r.Summary).ToArray());

        return rows.Any(r => r.TotalFileCount > 0)
            ? $"Dry run complete. {summary} Nothing was copied."
            : $"Dry run complete. {summary}";
    }

    #endregion

    #region Private Methods

    private static string ToYesNo(bool value) => value ? "Yes" : "No";

    #endregion
}
