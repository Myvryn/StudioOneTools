namespace StudioOneTools.Core.Models;

/// <summary>
/// What a backup of one song folder would copy, boiled down to a single line.
/// </summary>
public sealed class SongBackupFolderSummary
{
    public required string FolderName      { get; init; }

    /// <summary>Distinct subfolders, at any depth, that have at least one file to copy.</summary>
    public required int    SubFolderCount  { get; init; }

    /// <summary>True when at least one file under the song's top-level Master folder would be copied.</summary>
    public required bool   HasMasterFiles  { get; init; }

    /// <summary>True when at least one file under the song's top-level Mixdown folder would be copied.</summary>
    public required bool   HasMixdownFiles { get; init; }

    public required int    TotalFileCount  { get; init; }

    /// <summary>How many of <see cref="TotalFileCount"/> are not yet in the backup (the rest are updates).</summary>
    public required int    NewFileCount    { get; init; }
}
