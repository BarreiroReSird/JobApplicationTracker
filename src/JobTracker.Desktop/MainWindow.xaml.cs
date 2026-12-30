using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using JobTracker.Application.Import;
using JobTracker.Application.Models;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using Microsoft.Win32;

namespace JobTracker.Desktop;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private HorizontalAlignment _headerTextAlignment = HorizontalAlignment.Left;

    public HorizontalAlignment HeaderTextAlignment
    {
        get => _headerTextAlignment;
        private set
        {
            _headerTextAlignment = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HeaderTextAlignment)));
        }
    }

    private readonly JobApplicationService _service;
    private List<JobApplication> _allApps = new();
    private List<JobApplication> _filteredApps = new();
    private static string ColumnOrderFile => AppPaths.DataFile("column-order.json");
    private readonly AppSettings _settings = AppSettings.Load();
    private List<string> _defaultColumnOrder = new();
    private List<GhostItem> _ghosts = new();
    private List<FollowUpItem> _followUps = new();

    public MainWindow(JobApplicationService service)
    {
        InitializeComponent();
        _service = service;
        Loaded += MainWindow_Loaded;
        ReportsView.SizeChanged += (_, _) => UpdateReportsLayout();
        DashboardView.SizeChanged += (_, _) => UpdateDashboardLayout();
    }

    private void UpdateDashboardLayout()
    {
        if (DashboardView.ActualWidth <= 0)
        {
            return;
        }

        ApplyReportGridLayout(DashAlertsGrid, DashboardView.ActualWidth < 800 ? 1 : 2);
    }

    private void RootGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var narrow = e.NewSize.Width < 900;
        SidebarColumn.Width = new GridLength(narrow ? 64 : 220);

        var navMargin = new Thickness(narrow ? 8 : 15, 2, narrow ? 8 : 15, 2);
        var navPadding = new Thickness(narrow ? 8 : 15, 10, narrow ? 8 : 15, 10);
        foreach (var nav in new[] { NavDashboard, NavApplications, NavReports, NavSettings })
        {
            nav.Margin = navMargin;
            nav.Padding = navPadding;
        }

        var labelVisibility = narrow ? Visibility.Collapsed : Visibility.Visible;
        NavDashLabel.Visibility = labelVisibility;
        NavAppsLabel.Visibility = labelVisibility;
        NavReportsLabel.Visibility = labelVisibility;
        NavSettingsLabel.Visibility = labelVisibility;

        var contentMargin = new Thickness(narrow ? 12 : 30);
        ApplicationsView.Margin = contentMargin;
        DashboardView.Margin = contentMargin;
        ReportsView.Margin = contentMargin;
        SettingsView.Margin = contentMargin;
    }

    private void UpdateReportsLayout()
    {
        if (ReportsView.ActualWidth <= 0)
        {
            return;
        }

        var narrow = ReportsView.ActualWidth < 1100;
        ApplyReportGridLayout(ReportsCardsGrid, narrow ? 1 : 2);
    }

    private static void ApplyReportGridLayout(Grid grid, int columns)
    {
        var children = grid.Children.OfType<FrameworkElement>()
            .Where(c => c.Visibility != Visibility.Collapsed)
            .ToList();
        if (children.Count == 0)
        {
            return;
        }

        columns = Math.Min(columns, children.Count);
        var rows = (int)Math.Ceiling(children.Count / (double)columns);

        grid.RowDefinitions.Clear();
        for (var r = 0; r < rows; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        grid.ColumnDefinitions.Clear();
        for (var c = 0; c < columns; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            var row = i / columns;
            var col = i % columns;
            Grid.SetRow(child, row);
            Grid.SetColumn(child, col);
            var lastRowHasSpace = i == children.Count - 1 && children.Count % columns != 0;
            Grid.SetColumnSpan(child, columns > 1 && lastRowHasSpace ? columns - col : 1);
            child.Margin = columns == 1
                ? new Thickness(0, row == 0 ? 0 : 15, 0, 0)
                : new Thickness(col == 0 ? 0 : 15, row == 0 ? 0 : 15, 0, 0);
        }
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        StatusFilterBox.Items.Add("All Statuses");
        foreach (var status in Enum.GetValues<ApplicationStatus>())
        {
            StatusFilterBox.Items.Add(status);
        }
        StatusFilterBox.SelectedIndex = 0;

        _defaultColumnOrder = ApplicationsGrid.Columns
            .Select(c => c.Header?.ToString() ?? string.Empty)
            .ToList();
        ApplySavedColumnOrder();
        GhostDaysBox.Text = _settings.GhostInactiveDays.ToString();
        InitAlignmentBox();
        InitPaletteBox();
        InitListBoxes();
        BackupMaxBox.Text = _settings.BackupMaxCount.ToString();
        ApplyTextAlignment();
        ApplyDensity();
        ApplyTheme();
        SetActiveNav(NavDashboard);
        await LoadDataAsync();
        await LoadDashboardAsync();
        await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
    }

    private async Task LoadDataAsync()
    {
        _allApps = await _service.GetApplicationsAsync();
        UpdateColumnVisibility();
        ApplyFilter();

        var stats = await _service.GetStatisticsAsync();
        TotalText.Text = stats.TotalApplications.ToString();
        ResponseRateText.Text = $"{stats.ResponseRate}%";
        InterviewRateText.Text = $"{stats.InterviewRate}%";
        AvgResponseText.Text = stats.AverageResponseDays.ToString("0.0");
    }

    private void UpdateColumnVisibility()
    {
        var coreHeaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "Company", "Role", "Status", "Applied"
        };

        foreach (var column in ApplicationsGrid.Columns)
        {
            var header = column.Header?.ToString() ?? string.Empty;
            if (coreHeaders.Contains(header) || column is DataGridTemplateColumn)
            {
                column.Visibility = Visibility.Visible;
                continue;
            }

            if (column is not DataGridBoundColumn bound || bound.Binding is not Binding binding)
            {
                column.Visibility = Visibility.Visible;
                continue;
            }

            var path = binding.Path?.Path;
            var property = string.IsNullOrEmpty(path)
                ? null
                : typeof(JobApplication).GetProperty(path);

            column.Visibility = HasVisibleValue(property) ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private bool HasVisibleValue(System.Reflection.PropertyInfo? property)
    {
        if (property == null || _allApps.Count == 0)
        {
            return true;
        }

        foreach (var app in _allApps)
        {
            var value = property.GetValue(app);
            if (value == null)
            {
                continue;
            }

            if (value is string text && string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private void ApplyFilter()
    {
        IEnumerable<JobApplication> result = _allApps;

        if (StatusFilterBox.SelectedItem is ApplicationStatus status)
        {
            result = result.Where(a => a.CurrentStatus == status);
        }

        var term = SearchNormalizer.Normalize(SearchBox.Text);
        if (term.Length > 0)
        {
            result = result.Where(a =>
                SearchNormalizer.Normalize(a.CompanyName).Contains(term, StringComparison.Ordinal) ||
                SearchNormalizer.Normalize(a.RoleTitle).Contains(term, StringComparison.Ordinal) ||
                SearchNormalizer.Normalize(a.Location).Contains(term, StringComparison.Ordinal) ||
                SearchNormalizer.Normalize(a.Source).Contains(term, StringComparison.Ordinal) ||
                SearchNormalizer.Normalize(a.PostLink).Contains(term, StringComparison.Ordinal) ||
                SearchNormalizer.Normalize(a.CompanyWebsite).Contains(term, StringComparison.Ordinal) ||
                SearchNormalizer.Normalize(a.TechStack).Contains(term, StringComparison.Ordinal) ||
                SearchNormalizer.Normalize(a.SalaryRange).Contains(term, StringComparison.Ordinal) ||
                SearchNormalizer.Normalize(a.AskedSalaryRange).Contains(term, StringComparison.Ordinal) ||
                SearchNormalizer.Normalize(a.Notes).Contains(term, StringComparison.Ordinal) ||
                SearchNormalizer.Normalize(a.CurrentStatus.ToString()).Contains(term, StringComparison.Ordinal));
        }

        _filteredApps = result.ToList();
        var view = new ListCollectionView(_filteredApps);
        ApplicationsGrid.ItemsSource = view;

        var activeSort = ApplicationsGrid.Columns
            .Select(c => (Property: (c as DataGridBoundColumn)?.Binding is Binding b ? b.Path?.Path : null, c.SortDirection))
            .FirstOrDefault(x => x.SortDirection is not null && x.Property is not null);

        if (activeSort.Property is not null && activeSort.SortDirection is { } direction)
        {
            SetSort(view, activeSort.Property, direction);
        }
        else
        {
            ApplyDefaultSort(view);
        }
    }

    private void ApplicationsGrid_Sorting(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        if (ApplicationsGrid.ItemsSource is not ListCollectionView view ||
            e.Column is not DataGridBoundColumn bound ||
            bound.Binding is not Binding binding)
        {
            return;
        }

        var property = binding.Path?.Path;
        if (string.IsNullOrEmpty(property))
        {
            return;
        }

        var next = e.Column.SortDirection switch
        {
            null => ListSortDirection.Ascending,
            ListSortDirection.Ascending => ListSortDirection.Descending,
            _ => (ListSortDirection?)null
        };

        if (next is { } direction)
        {
            SetSort(view, property, direction);
        }
        else
        {
            ApplyDefaultSort(view);
        }
    }

    private void SetSort(ListCollectionView view, string property, ListSortDirection direction)
    {
        view.SortDescriptions.Clear();
        foreach (var column in ApplicationsGrid.Columns)
        {
            column.SortDirection = null;
        }

        view.SortDescriptions.Add(new SortDescription(property, direction));
        var sortColumn = ApplicationsGrid.Columns
            .OfType<DataGridBoundColumn>()
            .FirstOrDefault(c => (c.Binding as Binding)?.Path?.Path == property);
        if (sortColumn is not null)
        {
            sortColumn.SortDirection = direction;
        }
    }

    private void ApplyDefaultSort(ListCollectionView view)
    {
        view.SortDescriptions.Clear();
        foreach (var column in ApplicationsGrid.Columns)
        {
            column.SortDirection = null;
        }

        var (property, direction) = _settings.GridSort switch
        {
            "CompanyName" => ("CompanyName", ListSortDirection.Ascending),
            "AppliedAt" => ("AppliedAt", ListSortDirection.Descending),
            _ => ("LastUpdatedAt", ListSortDirection.Descending)
        };

        view.SortDescriptions.Add(new SortDescription(property, direction));
        var sortColumn = ApplicationsGrid.Columns
            .OfType<DataGridBoundColumn>()
            .FirstOrDefault(c => (c.Binding as Binding)?.Path?.Path == property);
        if (sortColumn is not null)
        {
            sortColumn.SortDirection = direction;
        }
    }

    private void UpdateStatusControls()
    {
        if (ApplicationsGrid.SelectedItem is not JobApplication app)
        {
            SelectedAppText.Text = "Select an application";
            return;
        }

        SelectedAppText.Text = $"{app.CompanyName} - {app.RoleTitle} ({UiText.StatusName(app.CurrentStatus)})";
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void StatusFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void ApplicationsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateStatusControls();
    }

    private async void ApplicationsGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (ApplicationsGrid.SelectedItem is not JobApplication app)
        {
            return;
        }

        var editWindow = new EditApplicationWindow(_service, app);
        editWindow.Owner = this;
        if (editWindow.ShowDialog() == true)
        {
            await RefreshActiveViewAsync();
            await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
        }
    }

    private async void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var addWindow = new AddApplicationWindow(_service);
        addWindow.Owner = this;
        if (addWindow.ShowDialog() == true)
        {
            await RefreshActiveViewAsync();
            await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
        }
    }

    private async void ImportFile_Click(object sender, RoutedEventArgs e)
    {
        var allExtensions = string.Join(";", TabularFileReader.SupportedExtensions.Select(e => "*" + e));
        var dialog = new OpenFileDialog
        {
            Filter = "Supported files|" + allExtensions + "|" +
                     "CSV/TSV (*.csv;*.tsv)|*.csv;*.tsv|" +
                     "JSON (*.json;*.ndjson;*.jsonl)|*.json;*.ndjson;*.jsonl|" +
                     "XML (*.xml)|*.xml|SQL (*.sql;*.dump)|*.sql;*.dump|" +
                     "Excel (*.xlsx;*.xls;*.xlsm)|*.xlsx;*.xls;*.xlsm|" +
                     "OpenDocument (*.ods)|*.ods|HTML (*.html;*.htm)|*.html;*.htm|PDF (*.pdf)|*.pdf|" +
                     "Parquet (*.parquet;*.parq)|*.parquet;*.parq|Avro (*.avro)|*.avro|BSON (*.bson)|*.bson|" +
                     "Arquivo/backup (*.zip;*.bacpac;*.bak;*.db;*.sqlite;*.sqlite3)|*.zip;*.bacpac;*.bak;*.db;*.sqlite;*.sqlite3|" +
                     "All files (*.*)|*.*",
            Title = "Import applications",
            CheckFileExists = false,
            ValidateNames = false
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        List<ImportedApplication> items;
        List<SkippedFile> skippedFiles;
        try
        {
            (items, skippedFiles) = ApplicationFileImporter.ImportWithIssues(dialog.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Could not read the selected file.\n\n{ex.Message}",
                "Import Failed");
            return;
        }

        if (items.Count == 0)
        {
            MessageBox.Show("No valid applications were found in this file.", "Import Failed");
            return;
        }

        var preview = new ImportPreviewWindow(items, Path.GetFileName(dialog.FileName)) { Owner = this };
        if (preview.ShowDialog() != true)
        {
            return;
        }

        List<ImportedApplication>? duplicatesToUpdate = null;
        var duplicates = await _service.FindDuplicateImportsAsync(items);
        if (duplicates.Count > 0)
        {
            var review = new DuplicateReviewWindow(duplicates) { Owner = this };
            if (review.ShowDialog() != true)
            {
                return;
            }

            duplicatesToUpdate = review.ItemsToUpdate;
        }

        var result = await _service.ImportApplicationsAsync(items, duplicatesToUpdate);
        var message = $"Imported {result.Imported} application(s).";
        if (result.Updated > 0)
        {
            message += $" {result.Updated} updated.";
        }

        message += $" {result.Duplicates} duplicate(s), {result.Invalid} invalid row(s) skipped.";
        if (skippedFiles.Count > 0)
        {
            var names = string.Join(", ", skippedFiles.Select(f => f.FileName).Take(5));
            message += $" {skippedFiles.Count} file(s) skipped: {names}" +
                (skippedFiles.Count > 5 ? "..." : string.Empty);
        }

        MessageBox.Show(message, "Import Complete");
        await RefreshActiveViewAsync();

        if (result.Imported > 0 || result.Updated > 0)
        {
            await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
        }
    }

    private async Task RefreshActiveViewAsync()
    {
        await LoadDataAsync();
        if (_activeNav == NavDashboard)
        {
            await LoadDashboardAsync();
        }
        else if (_activeNav == NavReports)
        {
            await LoadReportsAsync();
        }
    }

    private void ExportFile_Click(object sender, RoutedEventArgs e)
    {
        if (_filteredApps.Count == 0)
        {
            MessageBox.Show("There are no applications to export.", "Nothing to Export");
            return;
        }

        var dialog = new SaveFileDialog
        {
            Filter = ApplicationFileExporter.GetFilter(),
            FileName = $"JobTracker-Applications-{DateTime.Now:yyyyMMdd}.csv"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var bytes = ApplicationFileExporter.Export(_filteredApps, Path.GetExtension(dialog.FileName));
            File.WriteAllBytes(dialog.FileName, bytes);
            MessageBox.Show($"Exported to {dialog.FileName}", "Export Complete");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not export the file.\n\n{ex.Message}", "Export Failed");
        }
    }

    private async void NavDashboard_Click(object sender, MouseButtonEventArgs e)
    {
        await ShowDashboardViewAsync();
    }

    private void NavApplications_Click(object sender, MouseButtonEventArgs e)
    {
        ShowApplicationsView();
    }

    private async void NavReports_Click(object sender, MouseButtonEventArgs e)
    {
        await ShowReportsViewAsync();
    }

    private async void NavSettings_Click(object sender, MouseButtonEventArgs e)
    {
        await ShowSettingsViewAsync();
    }

    private Task ShowSettingsViewAsync()
    {
        SaveColumnOrder();
        ApplicationsView.Visibility = Visibility.Collapsed;
        ReportsView.Visibility = Visibility.Collapsed;
        DashboardView.Visibility = Visibility.Collapsed;
        SettingsView.Visibility = Visibility.Visible;
        SetActiveNav(NavSettings);
        return Task.CompletedTask;
    }

    private void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(GhostDaysBox.Text.Trim(), out var days) || days <= 0)
        {
            MessageBox.Show("The no-response days must be a positive number.", "Validation Error");
            return;
        }

        _settings.GhostInactiveDays = days;

        if (int.TryParse(BackupMaxBox.Text.Trim(), out var maxBackups))
        {
            _settings.BackupMaxCount = Math.Clamp(maxBackups, 1, 999);
            BackupMaxBox.Text = _settings.BackupMaxCount.ToString();
        }

        _settings.Save();
        MessageBox.Show("Settings saved.", "Settings");
    }

    private void InitAlignmentBox()
    {
        AlignmentBox.Items.Add("Left");
        AlignmentBox.Items.Add("Center");
        AlignmentBox.Items.Add("Right");
        AlignmentBox.SelectedItem = _settings.GridTextAlignment switch
        {
            "Center" => "Center",
            "Right" => "Right",
            _ => "Left"
        };
    }

    private void AlignmentBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AlignmentBox.SelectedItem is not string label)
        {
            return;
        }

        _settings.GridTextAlignment = label switch
        {
            "Center" => "Center",
            "Right" => "Right",
            _ => "Left"
        };
        _settings.Save();
        ApplyTextAlignment();
    }

    private void InitPaletteBox()
    {
        foreach (var name in ThemePalette.Names)
        {
            PaletteBox.Items.Add(ThemePalette.DisplayName(name));
        }

        PaletteBox.SelectedItem = ThemePalette.DisplayName(_settings.ColorPalette);
    }

    private void PaletteBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PaletteBox.SelectedItem is not string displayName)
        {
            return;
        }

        var palette = ThemePalette.KeyForDisplayName(displayName);
        _settings.ColorPalette = palette;
        _settings.Save();
        ThemePalette.Apply(palette);
        SetActiveNav(_activeNav ?? NavApplications);
    }

    private void InitListBoxes()
    {
        SortBox.Items.Add("Last Updated");
        SortBox.Items.Add("Company");
        SortBox.Items.Add("Applied");
        SortBox.SelectedItem = _settings.GridSort switch
        {
            "CompanyName" => "Company",
            "AppliedAt" => "Applied",
            _ => "Last Updated"
        };

        DensityBox.Items.Add("Comfortable");
        DensityBox.Items.Add("Compact");
        DensityBox.SelectedItem = _settings.GridDensity == "Compact" ? "Compact" : "Comfortable";
    }

    private void SortBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SortBox.SelectedItem is not string label)
        {
            return;
        }

        _settings.GridSort = label switch
        {
            "Company" => "CompanyName",
            "Applied" => "AppliedAt",
            _ => "LastUpdatedAt"
        };
        _settings.Save();
        ApplyFilter();
    }

    private void DensityBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DensityBox.SelectedItem is not string label)
        {
            return;
        }

        _settings.GridDensity = label == "Compact" ? "Compact" : "Comfortable";
        _settings.Save();
        ApplyDensity();
    }

    private void ApplyDensity()
    {
        ApplicationsGrid.RowHeight = _settings.GridDensity == "Compact" ? 32 : 45;
    }

    private void ApplyTextAlignment()
    {
        var alignment = _settings.GridTextAlignment switch
        {
            "Center" => TextAlignment.Center,
            "Right" => TextAlignment.Right,
            _ => TextAlignment.Left
        };

        var baseStyle = (Style)FindResource("CellTextStyle");
        foreach (var column in ApplicationsGrid.Columns.OfType<DataGridTextColumn>())
        {
            var style = new Style(typeof(TextBlock), baseStyle);
            style.Setters.Add(new Setter(TextBlock.TextAlignmentProperty, alignment));
            column.ElementStyle = style;
        }

        HeaderTextAlignment = alignment switch
        {
            TextAlignment.Center => HorizontalAlignment.Center,
            TextAlignment.Right => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Left
        };
    }

    private void ApplyTheme()
    {
        ThemePalette.Apply(_settings.ColorPalette);
    }

    private void OpenBackups_Click(object sender, RoutedEventArgs e)
    {
        BackupService.OpenBackupsFolder();
    }

    private async void SeedExamples_Click(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show(
            "Add sample applications? Only possible when the list is empty.",
            "Confirm",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        var count = await _service.SeedExampleApplicationsAsync();
        if (count == 0)
        {
            MessageBox.Show(
                "The list already has applications. Remove them first to load the samples.",
                "Sample Data");
            return;
        }

        await LoadDataAsync();
        await LoadDashboardAsync();
        await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
        MessageBox.Show($"{count} sample applications added.", "Sample Data");
    }

    private Border? _activeNav;

    private void BackupMaxBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (int.TryParse(BackupMaxBox.Text, out var max) && max >= 1)
        {
            _settings.BackupMaxCount = Math.Min(max, 999);
        }

        _settings.Save();
        BackupMaxBox.Text = _settings.BackupMaxCount.ToString();
    }

    private void ResetColumns_Click(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show(
            "Restore the original column order?",
            "Confirm",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        if (File.Exists(ColumnOrderFile))
        {
            File.Delete(ColumnOrderFile);
        }

        var columns = ApplicationsGrid.Columns
            .Cast<DataGridColumn>()
            .OrderBy(c => _defaultColumnOrder.IndexOf(c.Header?.ToString() ?? string.Empty))
            .ToList();
        ApplicationsGrid.Columns.Clear();
        foreach (var column in columns)
        {
            ApplicationsGrid.Columns.Add(column);
        }
    }

    private void BackToApplications_Click(object sender, RoutedEventArgs e)
    {
        ShowApplicationsView();
    }

    private void ShowApplicationsView()
    {
        ApplicationsView.Visibility = Visibility.Visible;
        ReportsView.Visibility = Visibility.Collapsed;
        DashboardView.Visibility = Visibility.Collapsed;
        SettingsView.Visibility = Visibility.Collapsed;
        SetActiveNav(NavApplications);
    }

    private async Task ShowDashboardViewAsync()
    {
        SaveColumnOrder();
        ApplicationsView.Visibility = Visibility.Collapsed;
        ReportsView.Visibility = Visibility.Collapsed;
        DashboardView.Visibility = Visibility.Visible;
        SettingsView.Visibility = Visibility.Collapsed;
        SetActiveNav(NavDashboard);
        await LoadDashboardAsync();
    }

    private async Task ShowReportsViewAsync()
    {
        SaveColumnOrder();
        ApplicationsView.Visibility = Visibility.Collapsed;
        ReportsView.Visibility = Visibility.Visible;
        DashboardView.Visibility = Visibility.Collapsed;
        SettingsView.Visibility = Visibility.Collapsed;
        SetActiveNav(NavReports);
        await LoadReportsAsync();
    }

    private async Task LoadDashboardAsync()
    {
        var stats = await _service.GetStatisticsAsync();

        DashTotalText.Text = stats.TotalApplications.ToString();
        DashResponseRateText.Text = $"{stats.ResponseRate}%";
        DashInterviewRateText.Text = $"{stats.InterviewRate}%";
        DashGhostRateText.Text = $"{stats.GhostRate}%";
        DashAvgResponseText.Text = stats.AverageResponseDays.ToString("0.0");

        _ghosts = (await _service.GetPossibleGhostsAsync(_settings.GhostInactiveDays))
            .Select(g => new GhostItem(g))
            .ToList();
        DashGhostsList.ItemsSource = _ghosts;

        var hasGhosts = _ghosts.Count > 0;
        DashGhostsList.Visibility = hasGhosts ? Visibility.Visible : Visibility.Collapsed;
        DashGhostEmpty.Visibility = hasGhosts ? Visibility.Collapsed : Visibility.Visible;
        DashGhostTitle.Text = hasGhosts
            ? $"{_ghosts.Count} possible ghost{(_ghosts.Count == 1 ? "" : "s")}"
            : "Ghosting Alerts";

        _followUps = (await _service.GetDueFollowUpsAsync())
            .Select(f => new FollowUpItem(f))
            .ToList();
        DashFollowUpList.ItemsSource = _followUps;

        var hasFollowUps = _followUps.Count > 0;
        DashFollowUpList.Visibility = hasFollowUps ? Visibility.Visible : Visibility.Collapsed;
        DashFollowUpEmpty.Visibility = hasFollowUps ? Visibility.Collapsed : Visibility.Visible;
        DashFollowUpTitle.Text = hasFollowUps
            ? $"{_followUps.Count} overdue follow-up{(_followUps.Count == 1 ? "" : "s")}"
            : "Overdue Follow-ups";

        var trackedTotal = stats.TotalApplications + stats.ConsideringCount;
        DashStatusList.ItemsSource = stats.StatusCounts
            .Select(s => new ReportRow
            {
                Label = s.Status.ToString(),
                CountText = s.Count.ToString(),
                BarWidth = BarWidth(s.Count, trackedTotal)
            })
            .ToList();

        var recent = (await _service.GetApplicationsAsync())
            .OrderByDescending(a => a.LastUpdatedAt)
            .Take(8)
            .ToList();
        DashRecentList.ItemsSource = recent;
        DashRecentEmpty.Visibility = recent.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void DashMarkGhosted_Click(object sender, RoutedEventArgs e)
    {
        if (DashGhostsList.SelectedItem is not GhostItem selected)
        {
            MessageBox.Show("Select an application in the ghosting list first.", "No Selection");
            return;
        }

        await _service.MarkAsGhostedAsync(selected.App.Id, "Marked as ghosted on the dashboard");
        await RefreshActiveViewAsync();
        await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
    }

    private async void DashOpenFollowUp_Click(object sender, RoutedEventArgs e)
    {
        if (DashFollowUpList.SelectedItem is not FollowUpItem selected)
        {
            MessageBox.Show("Select an application in the follow-ups list first.", "No Selection");
            return;
        }

        var editWindow = new EditApplicationWindow(_service, selected.App) { Owner = this };
        if (editWindow.ShowDialog() == true)
        {
            await RefreshActiveViewAsync();
            await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
        }
    }

    private void GoToReports_Click(object sender, RoutedEventArgs e)
    {
        _ = ShowReportsViewAsync();
    }

    private void SetActiveNav(Border active)
    {
        _activeNav = active;
        var inactiveText = (Brush)FindResource("TextSecondary");
        var inactiveIcon = (Brush)FindResource("TextMuted");
        var activeBrush = (Brush)FindResource("TextPrimary");
        var activeBackground = (Brush)FindResource("NavActiveBackground");

        foreach (var nav in new[] { NavDashboard, NavApplications, NavReports, NavSettings })
        {
            var isActive = nav == active;
            nav.Background = isActive ? activeBackground : Brushes.Transparent;

            if (nav.Child is StackPanel panel)
            {
                var index = 0;
                foreach (var textBlock in panel.Children.OfType<TextBlock>())
                {
                    textBlock.Foreground = isActive
                        ? activeBrush
                        : (index++ == 0 ? inactiveIcon : inactiveText);
                }
            }
        }
    }

    private const int MinMatureSample = 5;

    private async Task LoadReportsAsync()
    {
        var detail = await _service.GetDetailedStatisticsAsync();

        ReportTotalText.Text = detail.TotalApplications.ToString();

        var mature = detail.MatureApplicationCount;
        ReportMatureResponseCaption.Text = $"n={mature} ≥30d";
        ReportMatureInterviewCaption.Text = $"n={mature} ≥30d";
        if (mature > 0)
        {
            ReportMatureResponseText.Text = $"{detail.MatureResponseRate}%";
            ReportMatureInterviewText.Text = $"{detail.MatureInterviewRate}%";
        }
        else
        {
            ReportMatureResponseText.Text = "N/A";
            ReportMatureInterviewText.Text = "N/A";
        }

        ReportHiredText.Text = detail.HiredCount.ToString();
        ReportHiredCaption.Text = detail.TotalApplications > 0
            ? $"{detail.HireRate}% do total"
            : "N/A";

        var responseN = detail.ResponseTiming.Count;
        ReportMedianResponseCaption.Text = $"n={responseN}";
        ReportMedianResponseText.Text = responseN > 0
            ? detail.ResponseTiming.MedianDays.ToString("0.0")
            : "N/A";

        LoadDetailedReport(detail);
    }

    private void LoadDetailedReport(DetailedStatistics detail)
    {
        var total = detail.TotalApplications;

        FunnelReportList.ItemsSource = detail.Funnel
            .Select(f => new ReportRow
            {
                Label = f.Label,
                CountText = $"{f.Count} ({f.PercentOfTotal}%)"
            })
            .ToList();

        var timings = new[]
        {
            ("First response", detail.ResponseTiming),
            ("To interview", detail.InterviewTiming),
            ("To rejection", detail.RejectionTiming),
            ("To hire", detail.HireTiming),
            ("Between interviews", detail.InterviewGapTiming)
        }
        .Where(t => t.Item2.Count > 0)
        .Select(t => new TimingRow
        {
            Label = t.Item1,
            ValueText = $"{t.Item2.MedianDays:0.0} days (n={t.Item2.Count})"
        })
        .ToList();
        TimingReportList.ItemsSource = timings;

        var hasTimings = timings.Count > 0;
        TimingPanel.Visibility = hasTimings ? Visibility.Visible : Visibility.Collapsed;

        FunnelPanel.Visibility = detail.Funnel.Count > 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        var mature = detail.MatureApplicationCount;
        MaturityList.ItemsSource = mature > 0
            ? new[]
            {
                new TimingRow { Label = "Applications counted", ValueText = mature.ToString() },
                new TimingRow { Label = "Got a response", ValueText = $"{detail.MatureResponseRate:0.#}%" },
                new TimingRow { Label = "Reached interview", ValueText = $"{detail.MatureInterviewRate:0.#}%" },
                new TimingRow { Label = "No response (ghosted)", ValueText = $"{detail.MatureGhostRate:0.#}%" },
                new TimingRow { Label = "Hired", ValueText = $"{detail.MatureHireRate:0.#}%" }
            }
            : new[]
            {
                new TimingRow { Label = "No applications are 30+ days old yet", ValueText = "—" }
            };

        AgingReportList.ItemsSource = detail.PipelineAging
            .Where(b => b.Count > 0)
            .Select(b => new TimingRow
            {
                Label = FormatAgingLabel(b.Label),
                ValueText = b.Count.ToString()
            })
            .ToList();
        AgingPanel.Visibility = detail.PipelineAging.Any(b => b.Count > 0)
            ? Visibility.Visible
            : Visibility.Collapsed;
        MaturityPanel.Visibility = detail.TotalApplications > 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        SourceOutcomeList.ItemsSource = ToOutcomeRows(
            StatisticsCalculator.TopWithOthers(detail.SourceBreakdown, 8));
        WorkModelOutcomeList.ItemsSource = ToOutcomeRows(
            detail.WorkModelBreakdown, FormatWorkModelLabel);
        CompanyOutcomeList.ItemsSource = ToOutcomeRows(
            StatisticsCalculator.TopWithOthers(detail.CompanyBreakdown, 8));
        MonthOutcomeList.ItemsSource = ToOutcomeRows(
            detail.MonthlyBreakdown.OrderBy(s => s.Label).ToList(), FormatMonth);

        SourceOutcomePanel.Visibility = detail.SourceBreakdown.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        WorkModelOutcomePanel.Visibility = detail.WorkModelBreakdown.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        CompanyOutcomePanel.Visibility = detail.CompanyBreakdown.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        MonthOutcomePanel.Visibility = detail.MonthlyBreakdown.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        TechReportList.ItemsSource = BuildRows(detail.TopTechTags);
        TechPanel.Visibility = detail.TopTechTags.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        var roundSummary = new List<TimingRow>
        {
            new() { Label = "Reached interview", ValueText = detail.InterviewEvidenceCount.ToString() },
            new() { Label = "With recorded rounds", ValueText = detail.InterviewedAppsWithRounds.ToString() }
        };
        if (detail.InterviewedAppsWithRounds > 0)
        {
            roundSummary.Add(new TimingRow
            {
                Label = "Avg interviews per app",
                ValueText = detail.AverageInterviewsPerAppWithRounds.ToString("0.#")
            });
        }
        if (detail.InterviewGapTiming.Count > 0)
        {
            roundSummary.Add(new TimingRow
            {
                Label = "Median gap between rounds",
                ValueText = $"{detail.InterviewGapTiming.MedianDays:0.0} days"
            });
        }
        RoundsSummaryList.ItemsSource = roundSummary;

        var roundRows = detail.InterviewRoundReach.Where(r => r.AppsReached > 0).ToList();
        RoundReportList.ItemsSource = roundRows
            .Select(r => new ReportRow
            {
                Label = $"Reached round {r.Round}",
                CountText = r.AppsReached.ToString()
            })
            .ToList();
        RoundsPanel.Visibility = detail.InterviewEvidenceCount > 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        var salary = detail.Salary;
        SalaryPanel.Visibility = salary.OfferedCoveredCount > 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        var salaryRows = new List<TimingRow>();
        if (salary.OfferedCoveredCount > 0)
        {
            salaryRows.Add(new TimingRow
            {
                Label = "Applications with salary info",
                ValueText = $"{salary.OfferedCoveredCount} of {total} ({salary.OfferedCoverageRate:0.#}%)"
            });
            if (salary.MinOffered.HasValue)
            {
                salaryRows.Add(new TimingRow
                {
                    Label = "Advertised range",
                    ValueText = $"{FormatSalary(salary.MinOffered)} – {FormatSalary(salary.MaxOffered)}"
                });
                salaryRows.Add(new TimingRow
                {
                    Label = "Typical salary",
                    ValueText = FormatSalary(salary.MedianOffered)
                });
            }
            if (salary.ComparedCount > 0)
            {
                var diff = salary.MedianAskedMinusOffered ?? 0m;
                var sign = diff > 0 ? "+" : string.Empty;
                salaryRows.Add(new TimingRow
                {
                    Label = "Asked minus advertised",
                    ValueText = $"{sign}{FormatSalary(diff)} (median, n={salary.ComparedCount})"
                });
            }
        }
        SalarySummaryList.ItemsSource = salaryRows.Count > 0
            ? salaryRows
            : new[] { new TimingRow { Label = "No salary info recorded yet", ValueText = "—" } };

        SalaryBandReportList.ItemsSource = ToOutcomeRows(salary.SalaryBandBreakdown);

        UpdateReportsLayout();
    }

    private static List<OutcomeRow> ToOutcomeRows(
        IEnumerable<OutcomeStat> stats, Func<string, string>? labelFormatter = null)
    {
        return stats
            .Select(s => ToOutcomeRow(s, labelFormatter))
            .ToList();
    }

    private static OutcomeRow ToOutcomeRow(OutcomeStat stat, Func<string, string>? labelFormatter = null)
    {
        var hasSample = stat.MatureTotal >= MinMatureSample;
        return new OutcomeRow
        {
            Label = labelFormatter?.Invoke(stat.Label) ?? stat.Label,
            MatureText = stat.MatureTotal.ToString(),
            ResponseText = hasSample ? $"{stat.MatureResponseRate:0.#}%" : "—",
            InterviewText = hasSample ? $"{stat.MatureInterviewRate:0.#}%" : "—",
            HireText = hasSample ? $"{stat.MatureHireRate:0.#}%" : "—"
        };
    }

    private static string FormatWorkModelLabel(string label)
    {
        return Enum.TryParse<WorkModel>(label, out var model) ? UiText.WorkModelName(model) : label;
    }

    private static List<ReportRow> BuildRows(IEnumerable<NameCount> items)
    {
        return items
            .Select(i => new ReportRow
            {
                Label = i.Name,
                CountText = i.Count.ToString()
            })
            .ToList();
    }

    private static double BarWidth(int count, int total)
    {
        return total == 0 ? 0 : 200.0 * count / total;
    }

    private static string FormatAgingLabel(string label)
    {
        return label switch
        {
            "0-7" => "Last 7 days",
            "8-14" => "8–14 days ago",
            "15-30" => "15–30 days ago",
            "31-60" => "31–60 days ago",
            ">60" => "Over 60 days ago",
            _ => label
        };
    }

    private static string FormatSalary(decimal? value)
    {
        return value.HasValue ? value.Value.ToString("0.#") : "—";
    }

    private static string FormatMonth(string yearMonth)
    {
        return DateTime.TryParseExact(
            $"{yearMonth}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date)
            ? date.ToString("MMM yyyy", CultureInfo.InvariantCulture)
            : yearMonth;
    }

    private void ColumnOrder_Click(object sender, RoutedEventArgs e)
    {
        var headers = ApplicationsGrid.Columns
            .Select(c => c.Header?.ToString() ?? string.Empty)
            .ToList();

        var window = new ColumnOrderWindow(headers) { Owner = this };
        if (window.ShowDialog() != true)
        {
            return;
        }

        var ordered = window.GetOrderedHeaders();
        var columns = ApplicationsGrid.Columns
            .Cast<DataGridColumn>()
            .OrderBy(c => ordered.IndexOf(c.Header?.ToString() ?? string.Empty))
            .ToList();

        ApplicationsGrid.Columns.Clear();
        foreach (var column in columns)
        {
            ApplicationsGrid.Columns.Add(column);
        }

        SaveColumnOrder();
    }

    private void SaveColumnOrder()
    {
        var headers = ApplicationsGrid.Columns
            .Select(c => c.Header?.ToString() ?? string.Empty)
            .ToList();
        File.WriteAllText(ColumnOrderFile, JsonSerializer.Serialize(headers));
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        SaveColumnOrder();
        try
        {
            Task.Run(() => BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount))
                .Wait(TimeSpan.FromSeconds(10));
        }
        catch
        {
            // Closing must never be blocked by a backup.
        }
        base.OnClosing(e);
    }

    private void ApplySavedColumnOrder()
    {
        if (!File.Exists(ColumnOrderFile))
        {
            return;
        }

        var headers = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(ColumnOrderFile));
        if (headers == null || headers.Count == 0)
        {
            return;
        }

        var columns = ApplicationsGrid.Columns
            .Cast<DataGridColumn>()
            .OrderBy(c =>
            {
                var index = headers.IndexOf(c.Header?.ToString() ?? string.Empty);
                return index < 0 ? int.MaxValue : index;
            })
            .ToList();

        ApplicationsGrid.Columns.Clear();
        foreach (var column in columns)
        {
            ApplicationsGrid.Columns.Add(column);
        }
    }

    private async void ExportReportSummary_Click(object sender, RoutedEventArgs e)
    {
        var detail = await _service.GetDetailedStatisticsAsync();
        SaveExport(ExportService.DetailedStatisticsToMarkdown(detail), "md", "JobTracker-Report");
    }

    private async void ExportSummary_Click(object sender, RoutedEventArgs e)
    {
        var detail = await _service.GetDetailedStatisticsAsync();
        SaveExport(ExportService.DetailedStatisticsToMarkdown(detail), "md", "JobTracker-Summary");
    }

    private void SaveExport(string content, string extension, string defaultName, bool includeBom = false)
    {
        var dialog = new SaveFileDialog
        {
            Filter = $"{extension.ToUpper()} file (*.{extension})|*.{extension}",
            FileName = $"{defaultName}-{DateTime.Now:yyyyMMdd}.{extension}"
        };

        if (dialog.ShowDialog() == true)
        {
            var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: includeBom);
            File.WriteAllText(dialog.FileName, content, encoding);
            MessageBox.Show($"Exported to {dialog.FileName}", "Export Complete");
        }
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (ApplicationsGrid.SelectedItem is not JobApplication app)
        {
            MessageBox.Show("Select an application first.", "No Selection");
            return;
        }

        var confirm = MessageBox.Show(
            $"Delete {app.CompanyName} - {app.RoleTitle}?",
            "Confirm Deletion",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        await _service.DeleteApplicationAsync(app.Id);
        await RefreshActiveViewAsync();
        await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
    }

    private async void DeleteAllButton_Click(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show(
            "Delete all applications? This action cannot be undone.",
            "Confirm Full Deletion",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        await _service.DeleteAllApplicationsAsync();
        await RefreshActiveViewAsync();
        await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
    }

    private class ReportRow
    {
        public string Label { get; set; } = string.Empty;
        public string CountText { get; set; } = string.Empty;
        public int Count { get; set; }
        public double BarWidth { get; set; }
    }

    private class OutcomeRow
    {
        public string Label { get; set; } = string.Empty;
        public string MatureText { get; set; } = string.Empty;
        public string ResponseText { get; set; } = string.Empty;
        public string InterviewText { get; set; } = string.Empty;
        public string HireText { get; set; } = string.Empty;
    }

    private class TimingRow
    {
        public string Label { get; set; } = string.Empty;
        public string ValueText { get; set; } = string.Empty;
    }

    private class GhostItem
    {
        public JobApplication App { get; }

        public GhostItem(JobApplication app)
        {
            App = app;
        }

        public string Display =>
            $"{App.CompanyName} - {App.RoleTitle} ({(int)(DateTimeOffset.UtcNow - App.LastUpdatedAt).TotalDays} days without update)";
    }

    private class FollowUpItem
    {
        public JobApplication App { get; }

        public FollowUpItem(JobApplication app)
        {
            App = app;
        }

        public string Display =>
            $"{App.CompanyName} - {App.RoleTitle} (follow-up on {App.FollowUpAt:dd/MM/yyyy})";
    }
}
