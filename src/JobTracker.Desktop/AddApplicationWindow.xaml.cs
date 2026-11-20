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
        _service = service;
        WorkModelBox.ItemsSource = Enum.GetValues(typeof(WorkModel));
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

        await _service.AddApplicationAsync(
            CompanyBox.Text,
            RoleBox.Text,
            selectedModel,
            LocationBox.Text,
            SourceBox.Text,
            JobTitleBox.Text,
            PostLinkBox.Text,
            CompanyWebsiteBox.Text,
            SalaryBox.Text,
            AskedSalaryBox.Text,
            contractMonths
        );

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
