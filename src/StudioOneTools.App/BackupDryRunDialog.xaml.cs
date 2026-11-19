using System.IO;
using System.Text;
using System.Windows;
using StudioOneTools.App.ViewModels;
using StudioOneTools.Core.Models;
using Win32 = Microsoft.Win32;

namespace StudioOneTools.App;

public partial class BackupDryRunDialog : Window
{
    #region Fields

    private readonly SongBackupPlan _plan;
    private readonly bool           _includeUnusedFiles;
    private readonly DateTime       _generatedAt;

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

    private void SaveReportButton_OnClick(object sender, RoutedEventArgs e)
    {
        var dialog = new Win32.SaveFileDialog
        {
            AddExtension     = true,
            DefaultExt       = ".md",
            Filter           = "Markdown (*.md)|*.md",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            FileName         = SongBackupDryRunReport.SuggestFileName(_generatedAt),
            OverwritePrompt  = true,
            Title            = "Save the dry run report",
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var markdown = SongBackupDryRunReport.BuildMarkdown(_plan, _includeUnusedFiles, _generatedAt);

            File.WriteAllText(dialog.FileName, markdown, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            ReportStatusTextBlock.Text    = $"Report saved to {dialog.FileName}";
            ReportStatusTextBlock.ToolTip = dialog.FileName;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Windows.MessageBox.Show(this, ex.Message, "Could Not Save Report", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CloseButton_OnClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    #endregion
}
