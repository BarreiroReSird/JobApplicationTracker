using JobTracker.Application.Services;
using JobTracker.Domain.Enums;
using System.Windows;

namespace JobTracker.Desktop;

public partial class AddApplicationWindow : Window
{
    private readonly JobApplicationService _service;

    public AddApplicationWindow(JobApplicationService service)
    {
        InitializeComponent();
        WindowFit.FitToWorkArea(this);
        _service = service;
        WorkModelBox.ItemsSource = Enum.GetValues(typeof(WorkModel));
        AppliedAtPicker.SelectedDate = DateTime.Today;
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CompanyBox.Text) || string.IsNullOrWhiteSpace(RoleBox.Text))
        {
            MessageBox.Show("Empresa e Cargo são obrigatórios.", "Erro de Validação");
            return;
        }

        int? contractMonths = null;
        if (!string.IsNullOrWhiteSpace(ContractMonthsBox.Text))
        {
            if (!int.TryParse(ContractMonthsBox.Text.Trim(), out var months) || months < 0)
            {
                MessageBox.Show("Meses de Contrato tem de ser um número positivo.", "Erro de Validação");
                return;
            }
            contractMonths = months;
        }

        if (WorkModelBox.SelectedItem is not WorkModel selectedModel)
        {
            MessageBox.Show("Seleciona um Tipo de Presença.", "Erro de Validação");
            return;
        }

        var appliedAt = new DateTimeOffset(AppliedAtPicker.SelectedDate ?? DateTime.Today, TimeSpan.Zero);
        var duplicate = await _service.FindDuplicateAsync(
            CompanyBox.Text, RoleBox.Text, appliedAt);
        if (duplicate != null)
        {
            var answer = MessageBox.Show(
                $"Já existe uma candidatura para {duplicate.CompanyName} - {duplicate.RoleTitle} na mesma data.\n\nPode ser a mesma vaga ou uma oportunidade diferente. Queres adicionar mesmo assim?",
                "Possível Duplicado", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes)
            {
                return;
            }
        }

        var interviewDates = new List<DateTimeOffset?>
        {
            ToUtcDate(Interview1Picker.SelectedDate),
            ToUtcDate(Interview2Picker.SelectedDate),
            ToUtcDate(Interview3Picker.SelectedDate),
            ToUtcDate(Interview4Picker.SelectedDate),
            ToUtcDate(Interview5Picker.SelectedDate)
        };

        try
        {
            await _service.AddApplicationAsync(
                CompanyBox.Text,
                RoleBox.Text,
                selectedModel,
                LocationBox.Text,
                SourceBox.Text,
                PostLinkBox.Text,
                CompanyWebsiteBox.Text,
                SalaryBox.Text,
                AskedSalaryBox.Text,
                contractMonths,
                TechStackBox.Text,
                NotesBox.Text,
                appliedAt,
                interviewDates,
                ToUtcDate(FollowUpPicker.SelectedDate)
            );

            DialogResult = true;
            Close();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(ex.Message, "Erro de Validação");
        }
    }

    private static DateTimeOffset? ToUtcDate(DateTime? date)
    {
        return date.HasValue ? new DateTimeOffset(date.Value, TimeSpan.Zero) : null;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
