namespace StudioOneTools.Core.Models;

public sealed class SongBackupPlanFolder
{
    public required string                        SourceFolderPath      { get; init; }

    public required string                        DestinationFolderPath { get; init; }

    public required string                        FolderName            { get; init; }

    public required IReadOnlyList<SongBackupFile> FilesToCopy           { get; init; }

    public int FileCount                => FilesToCopy.Count;

    public int FileCountExcludingUnused => FilesToCopy.Count(f => !f.IsUnusedAudio);

    /// <summary>
    /// The files a real backup of this folder copies for the given option. Both the backup
    /// itself and the dry run use this, so a dry run lists exactly what a real run would copy.
    /// </summary>
    public IEnumerable<SongBackupFile> GetFilesToCopy(bool includeUnusedFiles) =>
        includeUnusedFiles ? FilesToCopy : FilesToCopy.Where(f => !f.IsUnusedAudio);

    /// <summary>
    /// One-line description of what a real backup of this folder would copy for the given option.
    /// Master and Mixdown are recognized the same way the rest of the app does: a top-level
    /// folder of that name inside the song folder, matched case-insensitively.
    /// </summary>
    public SongBackupFolderSummary Summarize(bool includeUnusedFiles)
    {
        var subFolders      = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var hasMasterFiles  = false;
        var hasMixdownFiles = false;
        var totalFileCount  = 0;
        var newFileCount    = 0;

        foreach (var file in GetFilesToCopy(includeUnusedFiles))
        {
            totalFileCount++;

            if (file.IsNew)
            {
                newFileCount++;
            }

            var segments = file.RelativePath.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);

            // Every segment but the last is a folder; record each folder along the way.
            var folderPath = string.Empty;

            for (var i = 0; i < segments.Length - 1; i++)
            {
                folderPath = i == 0 ? segments[0] : $"{folderPath}/{segments[i]}";
                subFolders.Add(folderPath);
            }

            if (segments.Length > 1)
            {
                hasMasterFiles  |= string.Equals(segments[0], "Master",  StringComparison.OrdinalIgnoreCase);
                hasMixdownFiles |= string.Equals(segments[0], "Mixdown", StringComparison.OrdinalIgnoreCase);
            }
        }

        return new SongBackupFolderSummary
        {
            FolderName      = FolderName,
            SubFolderCount  = subFolders.Count,
            HasMasterFiles  = hasMasterFiles,
            HasMixdownFiles = hasMixdownFiles,
            TotalFileCount  = totalFileCount,
            NewFileCount    = newFileCount,
        };
    }
}
