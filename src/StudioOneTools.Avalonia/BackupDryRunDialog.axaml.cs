using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;
using StudioOneTools.App.ViewModels;
using StudioOneTools.Avalonia.Services;
using StudioOneTools.Core.Models;

namespace StudioOneTools.Avalonia;

public partial class BackupDryRunDialog : Window
{
    #region Fields

    private readonly IStorageDialogService _storageDialogService = new StorageDialogService();
    private readonly SongBackupPlan        _plan;
    private readonly bool                  _includeUnusedFiles;
    private readonly DateTime              _generatedAt;

    #endregion

    #region Constructors

    public BackupDryRunDialog(SongBackupPlan plan, bool includeUnusedFiles)
    {
        InitializeComponent();

        _plan               = plan;
        _includeUnusedFiles = includeUnusedFiles;
        _generatedAt        = DateTime.Now;

        var rows = BackupDryRunFolderRow.Build(plan, includeUnusedFiles);

        SummaryText           = BackupDryRunFolderRow.BuildSummary(rows);
        SummaryTextBlock.Text = SummaryText;
        FilesGrid.ItemsSource = rows;
    }

    #endregion

    #region Properties

    /// <summary>One-line outcome, also shown in the main window's status bar.</summary>
    public string SummaryText { get; }

    #endregion

    #region Event Handlers

    private async void SaveReportButton_OnClick(object? sender, RoutedEventArgs e)
    {
        var path = await _storageDialogService.PickSaveFileAsync(
            this,
            "Save the dry run report",
            "Markdown",
            ["md"],
            SongBackupDryRunReport.SuggestFileName(_generatedAt),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));

        if (path is null)
        {
            return;
        }

        try
        {
            var markdown = SongBackupDryRunReport.BuildMarkdown(_plan, _includeUnusedFiles, _generatedAt);

            await File.WriteAllTextAsync(path, markdown, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            ReportStatusTextBlock.Text = $"Report saved to {path}";
            ToolTip.SetTip(ReportStatusTextBlock, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await MessageBoxService.ShowAsync(this, ex.Message, "Could Not Save Report", AppMessageBoxButton.OK, AppMessageBoxIcon.Error);
        }
    }

    private void CloseButton_OnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    #endregion
}
