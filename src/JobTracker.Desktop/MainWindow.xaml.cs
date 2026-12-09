using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using JobTracker.Application.Import;
using JobTracker.Application.Models;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using Microsoft.Win32;

namespace JobTracker.Desktop;

public partial class MainWindow : Window
{
    private readonly JobApplicationService _service;
    private List<JobApplication> _allApps = new();
    private List<JobApplication> _filteredApps = new();
    private static string ColumnOrderFile => AppPaths.DataFile("column-order.json");
    private readonly AppSettings _settings = AppSettings.Load();
    private List<string> _defaultColumnOrder = new();
    private List<GhostItem> _ghosts = new();
    private ApplicationStatistics? _reportStats;

    public MainWindow(JobApplicationService service)
    {
        InitializeComponent();
        _service = service;
        Loaded += MainWindow_Loaded;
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
        await LoadDataAsync();
        await LoadDashboardAsync();
    }

    private async Task LoadDataAsync()
    {
        _allApps = await _service.GetApplicationsAsync();
        ApplyFilter();

        var stats = await _service.GetStatisticsAsync();
        TotalText.Text = stats.TotalApplications.ToString();
        ResponseRateText.Text = $"{stats.ResponseRate}%";
        InterviewRateText.Text = $"{stats.InterviewRate}%";
        AvgResponseText.Text = stats.AverageResponseDays.ToString("0.0");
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
        ApplicationsGrid.ItemsSource = _filteredApps;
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
        }
    }

    private async void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var addWindow = new AddApplicationWindow(_service);
        addWindow.Owner = this;
        if (addWindow.ShowDialog() == true)
        {
            await LoadDataAsync();
        }
    }

    private async void ImportFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Ficheiros suportados (*.csv;*.tsv;*.xlsx;*.ods;*.html;*.htm;*.pdf)|*.csv;*.tsv;*.xlsx;*.ods;*.html;*.htm;*.pdf|" +
                     "CSV (*.csv)|*.csv|TSV (*.tsv)|*.tsv|Excel (*.xlsx)|*.xlsx|OpenDocument (*.ods)|*.ods|" +
                     "HTML (*.html;*.htm)|*.html;*.htm|PDF (*.pdf)|*.pdf|Todos os ficheiros (*.*)|*.*",
            Title = "Importar candidaturas"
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

        var imported = await _service.ImportApplicationsAsync(items);
        MessageBox.Show(
            $"Importadas {imported} candidatura(s). {items.Count - imported} linha(s) foram ignoradas por serem duplicadas ou inválidas.",
            "Importação Concluída");
        await LoadDataAsync();
    }

    private void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        ExportList(ExportService.ApplicationsToCsv, "csv", "JobTracker-Applications");
    }

    private void ExportMarkdown_Click(object sender, RoutedEventArgs e)
    {
        ExportList(ExportService.ApplicationsToMarkdown, "md", "JobTracker-Applications");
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
        _settings.Save();
        MessageBox.Show("Definições guardadas.", "Definições");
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
    }

    private void GoToReports_Click(object sender, RoutedEventArgs e)
    {
        _ = ShowReportsViewAsync();
    }

    private void SetActiveNav(Border active)
    {
        var inactiveText = new SolidColorBrush(Color.FromRgb(0x4B, 0x55, 0x63));
        var inactiveIcon = new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80));
        var activeBrush = new SolidColorBrush(Color.FromRgb(0x11, 0x18, 0x27));
        var activeBackground = new SolidColorBrush(Color.FromRgb(0xE5, 0xE7, 0xEB));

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
        _reportStats = await _service.GetStatisticsAsync();
        var stats = _reportStats;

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

    private void ExportReportSummary_Click(object sender, RoutedEventArgs e)
    {
        if (_reportStats == null)
        {
            return;
        }

        SaveExport(ExportService.StatisticsToMarkdown(_reportStats), "md", "JobTracker-Report");
    }

    private async void ExportSummary_Click(object sender, RoutedEventArgs e)
    {
        var stats = await _service.GetStatisticsAsync();
        SaveExport(ExportService.StatisticsToMarkdown(stats), "md", "JobTracker-Summary");
    }

    private void ExportList(Func<IEnumerable<JobApplication>, string> exporter, string extension, string defaultName)
    {
        if (_filteredApps.Count == 0)
        {
            MessageBox.Show("Não há candidaturas para exportar.", "Nada para Exportar");
            return;
        }

        SaveExport(exporter(_filteredApps), extension, defaultName);
    }

    private void SaveExport(string content, string extension, string defaultName)
    {
        var dialog = new SaveFileDialog
        {
            Filter = $"{extension.ToUpper()} file (*.{extension})|*.{extension}",
            FileName = $"{defaultName}-{DateTime.Now:yyyyMMdd}.{extension}"
        };

        if (dialog.ShowDialog() == true)
        {
            File.WriteAllText(dialog.FileName, content);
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
}
