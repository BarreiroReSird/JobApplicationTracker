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
    }

    private void UpdateReportsLayout()
    {
        if (ReportsView.ActualWidth <= 0)
        {
            return;
        }

        var narrow = ReportsView.ActualWidth < 1100;
        ApplyReportGridLayout(StatusMonthlyGrid, narrow ? 1 : 2);
        ApplyReportGridLayout(SourceCompaniesGrid, narrow ? 1 : 2);
        ApplyReportGridLayout(TripleGrid, narrow ? 1 : 3);
        ApplyReportGridLayout(FunnelTimingGrid, narrow ? 1 : 2);
        ApplyReportGridLayout(MaturityAgingGrid, narrow ? 1 : 2);
        ApplyReportGridLayout(BreakdownsGrid, narrow ? 1 : 2);
        ApplyReportGridLayout(RoundsTransitionsGrid, narrow ? 1 : 2);
    }

    private static void ApplyReportGridLayout(Grid grid, int columns)
    {
        var children = grid.Children.OfType<FrameworkElement>().ToList();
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
            child.Margin = columns == 1
                ? new Thickness(0, row == 0 ? 0 : 15, 0, 0)
                : new Thickness(col == 0 ? 0 : 15, row == 0 ? 0 : 15, 0, 0);
        }
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        StatusFilterBox.Items.Add("Todos os Estados");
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
            "Empresa", "Cargo", "Estado", "Candidatura"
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
                SearchNormalizer.Normalize(a.JobTitle).Contains(term, StringComparison.Ordinal) ||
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
            SelectedAppText.Text = "Seleciona uma candidatura";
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
            await LoadDataAsync();
            await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
        }
    }

    private async void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var addWindow = new AddApplicationWindow(_service);
        addWindow.Owner = this;
        if (addWindow.ShowDialog() == true)
        {
            await LoadDataAsync();
            await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
        }
    }

    private async void ImportFile_Click(object sender, RoutedEventArgs e)
    {
        var allExtensions = string.Join(";", TabularFileReader.SupportedExtensions.Select(e => "*" + e));
        var dialog = new OpenFileDialog
        {
            Filter = "Ficheiros suportados|" + allExtensions + "|" +
                     "CSV/TSV (*.csv;*.tsv)|*.csv;*.tsv|" +
                     "JSON (*.json;*.ndjson;*.jsonl)|*.json;*.ndjson;*.jsonl|" +
                     "XML (*.xml)|*.xml|SQL (*.sql;*.dump)|*.sql;*.dump|" +
                     "Excel (*.xlsx;*.xls;*.xlsm)|*.xlsx;*.xls;*.xlsm|" +
                     "OpenDocument (*.ods)|*.ods|HTML (*.html;*.htm)|*.html;*.htm|PDF (*.pdf)|*.pdf|" +
                     "Parquet (*.parquet;*.parq)|*.parquet;*.parq|Avro (*.avro)|*.avro|BSON (*.bson)|*.bson|" +
                     "Arquivo/backup (*.zip;*.bacpac;*.bak;*.db;*.sqlite;*.sqlite3)|*.zip;*.bacpac;*.bak;*.db;*.sqlite;*.sqlite3|" +
                     "Todos os ficheiros (*.*)|*.*",
            Title = "Importar candidaturas",
            CheckFileExists = false,
            ValidateNames = false
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        List<ImportedApplication> items;
        try
        {
            items = ApplicationFileImporter.Import(dialog.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Não foi possível ler o ficheiro selecionado.\n\n{ex.Message}",
                "Falha na Importação");
            return;
        }

        if (items.Count == 0)
        {
            MessageBox.Show("Não foram encontradas candidaturas válidas neste ficheiro.", "Falha na Importação");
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
        var message = $"Importadas {result.Imported} candidatura(s).";
        if (result.Updated > 0)
        {
            message += $" {result.Updated} atualizada(s).";
        }

        message += $" {result.Duplicates} duplicada(s), {result.Invalid} inválida(s) ignorada(s).";
        MessageBox.Show(message, "Importação Concluída");
        await LoadDataAsync();
        if (result.Imported > 0 || result.Updated > 0)
        {
            await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
        }
    }

    private void ExportFile_Click(object sender, RoutedEventArgs e)
    {
        if (_filteredApps.Count == 0)
        {
            MessageBox.Show("Não há candidaturas para exportar.", "Nada para Exportar");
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
            MessageBox.Show($"Exportado para {dialog.FileName}", "Exportação Concluída");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Não foi possível exportar o ficheiro.\n\n{ex.Message}", "Falha na Exportação");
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
            MessageBox.Show("Os dias sem resposta têm de ser um número positivo.", "Erro de Validação");
            return;
        }

        _settings.GhostInactiveDays = days;

        if (int.TryParse(BackupMaxBox.Text.Trim(), out var maxBackups))
        {
            _settings.BackupMaxCount = Math.Clamp(maxBackups, 1, 999);
            BackupMaxBox.Text = _settings.BackupMaxCount.ToString();
        }

        _settings.Save();
        MessageBox.Show("Definições guardadas.", "Definições");
    }

    private void InitAlignmentBox()
    {
        AlignmentBox.Items.Add("Esquerda");
        AlignmentBox.Items.Add("Centro");
        AlignmentBox.Items.Add("Direita");
        AlignmentBox.SelectedItem = _settings.GridTextAlignment switch
        {
            "Center" => "Centro",
            "Right" => "Direita",
            _ => "Esquerda"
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
            "Centro" => "Center",
            "Direita" => "Right",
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
        SortBox.Items.Add("Última Atualização");
        SortBox.Items.Add("Empresa");
        SortBox.Items.Add("Candidatura");
        SortBox.SelectedItem = _settings.GridSort switch
        {
            "CompanyName" => "Empresa",
            "AppliedAt" => "Candidatura",
            _ => "Última Atualização"
        };

        DensityBox.Items.Add("Confortável");
        DensityBox.Items.Add("Compacto");
        DensityBox.SelectedItem = _settings.GridDensity == "Compact" ? "Compacto" : "Confortável";
    }

    private void SortBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SortBox.SelectedItem is not string label)
        {
            return;
        }

        _settings.GridSort = label switch
        {
            "Empresa" => "CompanyName",
            "Candidatura" => "AppliedAt",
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

        _settings.GridDensity = label == "Compacto" ? "Compact" : "Comfortable";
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
            "Adicionar candidaturas de exemplo? Só é possível quando a lista está vazia.",
            "Confirmar",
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
                "A lista já tem candidaturas. Remove-as primeiro para carregar os exemplos.",
                "Dados de Exemplo");
            return;
        }

        await LoadDataAsync();
        await LoadDashboardAsync();
        await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
        MessageBox.Show($"{count} candidaturas de exemplo adicionadas.", "Dados de Exemplo");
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
            "Repor a ordem original das colunas?",
            "Confirmar",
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
            ? $"{_ghosts.Count} possível(is) ghost{(_ghosts.Count == 1 ? "" : "s")}"
            : "Alertas de Ghosting";

        _followUps = (await _service.GetDueFollowUpsAsync())
            .Select(f => new FollowUpItem(f))
            .ToList();
        DashFollowUpList.ItemsSource = _followUps;

        var hasFollowUps = _followUps.Count > 0;
        DashFollowUpList.Visibility = hasFollowUps ? Visibility.Visible : Visibility.Collapsed;
        DashFollowUpEmpty.Visibility = hasFollowUps ? Visibility.Collapsed : Visibility.Visible;
        DashFollowUpTitle.Text = hasFollowUps
            ? $"{_followUps.Count} follow-up{(_followUps.Count == 1 ? "" : "s")} em atraso"
            : "Follow-ups em atraso";

        DashStatusList.ItemsSource = stats.StatusCounts
            .Select(s => new ReportRow
            {
                Label = s.Status.ToString(),
                CountText = s.Count.ToString(),
                BarWidth = BarWidth(s.Count, stats.TotalApplications)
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
            MessageBox.Show("Seleciona primeiro uma candidatura na lista de ghosting.", "Sem Seleção");
            return;
        }

        await _service.MarkAsGhostedAsync(selected.App.Id, "Marcada como ghosted no painel");
        await LoadDashboardAsync();
        await LoadDataAsync();
        await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
    }

    private async void DashOpenFollowUp_Click(object sender, RoutedEventArgs e)
    {
        if (DashFollowUpList.SelectedItem is not FollowUpItem selected)
        {
            MessageBox.Show("Seleciona primeiro uma candidatura na lista de follow-ups.", "Sem Seleção");
            return;
        }

        var editWindow = new EditApplicationWindow(_service, selected.App) { Owner = this };
        if (editWindow.ShowDialog() == true)
        {
            await LoadDashboardAsync();
            await LoadDataAsync();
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

    private async Task LoadReportsAsync()
    {
        var stats = await _service.GetStatisticsAsync();
        var detail = await _service.GetDetailedStatisticsAsync();

        ReportTotalText.Text = stats.TotalApplications.ToString();
        ReportResponseRateText.Text = $"{stats.ResponseRate}%";
        ReportInterviewRateText.Text = $"{stats.InterviewRate}%";
        ReportGhostRateText.Text = $"{stats.GhostRate}%";
        ReportHiredText.Text = stats.HiredCount.ToString();
        ReportAvgResponseText.Text = stats.AverageResponseDays.ToString("0.0");
        ReportAvgInterviewText.Text = stats.AverageInterviewDays.ToString("0.0");
        ReportAvgRejectionText.Text = stats.AverageRejectionDays.ToString("0.0");

        StatusReportList.ItemsSource = stats.StatusCounts
            .Select(s => new ReportRow
            {
                Label = UiText.StatusName(s.Status),
                CountText = s.Count.ToString(),
                BarWidth = BarWidth(s.Count, stats.TotalApplications)
            })
            .ToList();

        MonthlyReportList.ItemsSource = BuildBarRows(
            stats.MonthlyCounts.Select(m => new NameCount { Name = FormatMonth(m.Name), Count = m.Count }));

        SourcesReportList.ItemsSource = BuildRows(stats.TopSources);
        TechReportList.ItemsSource = BuildRows(stats.TopTechTags);
        WorkModelReportList.ItemsSource = BuildRows(stats.WorkModelCounts
            .Select(m => new NameCount
            {
                Name = Enum.TryParse<WorkModel>(m.Name, out var model) ? UiText.WorkModelName(model) : m.Name,
                Count = m.Count
            }));
        CompaniesReportList.ItemsSource = BuildRows(stats.TopCompanies);

        SourcePerfList.ItemsSource = stats.SourceStats
            .Select(s => new SourcePerfRow
            {
                Label = s.Name,
                TotalText = s.Total.ToString(),
                ResponseText = $"{s.ResponseRate}%",
                InterviewText = $"{s.InterviewRate}%"
            })
            .ToList();

        FunnelList.ItemsSource = new[]
            {
                new ReportRow { Label = "Candidaturas", Count = stats.TotalApplications },
                new ReportRow { Label = "Com Resposta", Count = stats.RespondedCount },
                new ReportRow { Label = "Com Entrevista", Count = stats.InterviewReachedCount },
                new ReportRow { Label = "Rejeitadas", Count = stats.RejectedCount },
                new ReportRow { Label = "Sem Resposta", Count = stats.GhostedCount },
                new ReportRow { Label = "Contratadas", Count = stats.HiredCount }
            }
            .Select(r =>
            {
                r.CountText = $"{r.Count} ({PercentText(r.Count, stats.TotalApplications)})";
                r.BarWidth = BarWidth(r.Count, stats.TotalApplications);
                return r;
            })
            .ToList();

        LoadDetailedReport(detail);
    }

    private void LoadDetailedReport(DetailedStatistics detail)
    {
        var total = detail.TotalApplications;

        FunnelReportList.ItemsSource = detail.Funnel
            .Select(f => new ReportRow
            {
                Label = f.Label,
                CountText = $"{f.Count} ({f.PercentOfTotal}%)",
                BarWidth = BarWidth(f.Count, total)
            })
            .ToList();

        var timings = new[]
        {
            ("Resposta", detail.ResponseTiming),
            ("Entrevista", detail.InterviewTiming),
            ("Rejeição", detail.RejectionTiming),
            ("Contratação", detail.HireTiming),
            ("Entre rondas", detail.InterviewGapTiming)
        }
        .Where(t => t.Item2.Count > 0)
        .Select(t => new TimingRow
        {
            Label = t.Item1,
            CountText = t.Item2.Count.ToString(),
            MeanText = t.Item2.MeanDays.ToString("0.0"),
            MedianText = t.Item2.MedianDays.ToString("0.0"),
            P25Text = t.Item2.P25Days.ToString("0.0"),
            P75Text = t.Item2.P75Days.ToString("0.0")
        })
        .ToList();
        TimingReportList.ItemsSource = timings;

        var hasTimings = timings.Count > 0;
        TimingPanel.Visibility = hasTimings ? Visibility.Visible : Visibility.Collapsed;

        FunnelTimingGrid.Visibility = detail.Funnel.Count > 0 || hasTimings
            ? Visibility.Visible
            : Visibility.Collapsed;

        if (detail.MatureApplicationCount > 0)
        {
            MaturityText.Text =
                $"{detail.MatureApplicationCount} candidaturas com ≥ 30 dias — " +
                $"resposta {detail.MatureResponseRate}%, entrevista {detail.MatureInterviewRate}%";
        }
        else
        {
            MaturityText.Text = "Sem candidaturas com 30 ou mais dias.";
        }

        var maxAging = detail.PipelineAging.Count == 0 ? 0 : detail.PipelineAging.Max(b => b.Count);
        AgingReportList.ItemsSource = detail.PipelineAging
            .Select(b => new ReportRow
            {
                Label = b.Label,
                CountText = b.Count.ToString(),
                BarWidth = maxAging == 0 ? 0 : 200.0 * b.Count / maxAging
            })
            .ToList();
        AgingPanel.Visibility = detail.PipelineAging.Any(b => b.Count > 0)
            ? Visibility.Visible
            : Visibility.Collapsed;
        MaturityPanel.Visibility = detail.TotalApplications > 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        SourceOutcomeList.ItemsSource = detail.SourceBreakdown.Select(ToOutcomeRow).ToList();
        WorkModelOutcomeList.ItemsSource = detail.WorkModelBreakdown
            .Select(s => ToOutcomeRow(s, FormatWorkModelLabel))
            .ToList();
        CompanyOutcomeList.ItemsSource = detail.CompanyBreakdown.Select(ToOutcomeRow).ToList();
        MonthOutcomeList.ItemsSource = detail.MonthlyBreakdown
            .Select(s => ToOutcomeRow(s, FormatMonth))
            .ToList();

        SourceOutcomePanel.Visibility = detail.SourceBreakdown.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        WorkModelOutcomePanel.Visibility = detail.WorkModelBreakdown.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        CompanyOutcomePanel.Visibility = detail.CompanyBreakdown.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        MonthOutcomePanel.Visibility = detail.MonthlyBreakdown.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        var maxRoundReach = detail.InterviewRoundReach.Count == 0
            ? 0
            : detail.InterviewRoundReach.Max(r => r.AppsReached);
        RoundReportList.ItemsSource = detail.InterviewRoundReach
            .Select(r => new ReportRow
            {
                Label = $"Ronda {r.Round}",
                CountText = r.AppsReached.ToString(),
                BarWidth = maxRoundReach == 0 ? 0 : 200.0 * r.AppsReached / maxRoundReach
            })
            .ToList();
        RoundsAvgText.Text = detail.InterviewReachedCount > 0
            ? $"Média de {detail.AverageInterviewsPerInterviewedApp} entrevistas por candidatura em entrevista."
            : string.Empty;
        var hasRounds = detail.InterviewRoundReach.Count > 0;
        RoundsPanel.Visibility = hasRounds ? Visibility.Visible : Visibility.Collapsed;

        TransitionReportList.ItemsSource = detail.Transitions
            .Select(t => new TransitionRow
            {
                FromText = UiText.StatusName(t.FromStatus),
                ToText = UiText.StatusName(t.ToStatus),
                CountText = t.Count.ToString()
            })
            .ToList();
        TransitionsPanel.Visibility = detail.Transitions.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        var salary = detail.Salary;
        if (salary.OfferedCoveredCount > 0)
        {
            SalarySummaryText.Text =
                $"Salário oferecido preenchido em {salary.OfferedCoveredCount}/{total} candidaturas ({salary.OfferedCoverageRate}%)." +
                (salary.MinOffered.HasValue
                    ? $" Intervalo {salary.MinOffered}-{salary.MaxOffered}, mediana {salary.MedianOffered}."
                    : string.Empty) +
                (salary.ComparedCount > 0
                    ? $" Pedido vs. oferecido ({salary.ComparedCount} comparadas): mediana pedido−oferecido {salary.MedianAskedMinusOffered}."
                    : string.Empty);
        }
        else
        {
            SalarySummaryText.Text = "Nenhuma candidatura com salário oferecido preenchido.";
        }

        SalaryBandReportList.ItemsSource = salary.SalaryBandBreakdown
            .Select(b => new OutcomeRow
            {
                Label = b.Label,
                TotalText = b.Total.ToString(),
                ResponseText = $"{b.ResponseRate}%",
                InterviewText = $"{b.InterviewRate}%",
                HireText = $"{b.HireRate}%",
                MedianText = b.MedianResponseDays.ToString("0.0")
            })
            .ToList();
        SalaryPanel.Visibility = salary.OfferedCoveredCount > 0 || salary.SalaryBandBreakdown.Count > 0
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private static OutcomeRow ToOutcomeRow(OutcomeStat stat) => ToOutcomeRow(stat, s => s);

    private static OutcomeRow ToOutcomeRow(OutcomeStat stat, Func<string, string> labelFormatter)
    {
        return new OutcomeRow
        {
            Label = labelFormatter(stat.Label),
            TotalText = stat.Total.ToString(),
            ResponseText = $"{stat.ResponseRate}%",
            InterviewText = $"{stat.InterviewRate}%",
            HireText = $"{stat.HireRate}%",
            MedianText = stat.MedianResponseDays.ToString("0.0")
        };
    }

    private static string FormatWorkModelLabel(string label)
    {
        return Enum.TryParse<WorkModel>(label, out var model) ? UiText.WorkModelName(model) : label;
    }

    private static List<ReportRow> BuildBarRows(IEnumerable<NameCount> items)
    {
        var list = items.ToList();
        var max = list.Count == 0 ? 0 : list.Max(i => i.Count);
        return list
            .Select(i => new ReportRow
            {
                Label = i.Name,
                CountText = i.Count.ToString(),
                BarWidth = max == 0 ? 0 : 200.0 * i.Count / max
            })
            .ToList();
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

    private static string PercentText(int count, int total)
    {
        return total == 0 ? "0%" : $"{Math.Round(count * 100.0 / total, 1)}%";
    }

    private static string FormatMonth(string yearMonth)
    {
        return DateTime.TryParseExact(
            $"{yearMonth}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date)
            ? date.ToString("MMM yyyy", new CultureInfo("pt-PT"))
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
            MessageBox.Show($"Exportado para {dialog.FileName}", "Exportação Concluída");
        }
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (ApplicationsGrid.SelectedItem is not JobApplication app)
        {
            MessageBox.Show("Seleciona primeiro uma candidatura.", "Sem Seleção");
            return;
        }

        var confirm = MessageBox.Show(
            $"Eliminar {app.CompanyName} - {app.RoleTitle}?",
            "Confirmar Eliminação",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        await _service.DeleteApplicationAsync(app.Id);
        await LoadDataAsync();
        await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
    }

    private async void DeleteAllButton_Click(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show(
            "Eliminar todas as candidaturas? Esta ação não pode ser anulada.",
            "Confirmar Eliminação Total",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        await _service.DeleteAllApplicationsAsync();
        await LoadDataAsync();
        await BackupService.CreateBackupAsync(_service, _settings.BackupMaxCount);
    }

    private class ReportRow
    {
        public string Label { get; set; } = string.Empty;
        public string CountText { get; set; } = string.Empty;
        public int Count { get; set; }
        public double BarWidth { get; set; }
    }

    private class SourcePerfRow
    {
        public string Label { get; set; } = string.Empty;
        public string TotalText { get; set; } = string.Empty;
        public string ResponseText { get; set; } = string.Empty;
        public string InterviewText { get; set; } = string.Empty;
    }

    private class OutcomeRow
    {
        public string Label { get; set; } = string.Empty;
        public string TotalText { get; set; } = string.Empty;
        public string ResponseText { get; set; } = string.Empty;
        public string InterviewText { get; set; } = string.Empty;
        public string HireText { get; set; } = string.Empty;
        public string MedianText { get; set; } = string.Empty;
    }

    private class TimingRow
    {
        public string Label { get; set; } = string.Empty;
        public string CountText { get; set; } = string.Empty;
        public string MeanText { get; set; } = string.Empty;
        public string MedianText { get; set; } = string.Empty;
        public string P25Text { get; set; } = string.Empty;
        public string P75Text { get; set; } = string.Empty;
    }

    private class TransitionRow
    {
        public string FromText { get; set; } = string.Empty;
        public string ToText { get; set; } = string.Empty;
        public string CountText { get; set; } = string.Empty;
    }

    private class GhostItem
    {
        public JobApplication App { get; }

        public GhostItem(JobApplication app)
        {
            App = app;
        }

        public string Display =>
            $"{App.CompanyName} - {App.RoleTitle} ({(int)(DateTimeOffset.UtcNow - App.LastUpdatedAt).TotalDays} dias sem atualização)";
    }

    private class FollowUpItem
    {
        public JobApplication App { get; }

        public FollowUpItem(JobApplication app)
        {
            App = app;
        }

        public string Display =>
            $"{App.CompanyName} - {App.RoleTitle} (follow-up em {App.FollowUpAt:dd/MM/yyyy})";
    }
}
