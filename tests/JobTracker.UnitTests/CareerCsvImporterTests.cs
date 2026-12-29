using JobTracker.Application.Services;
using JobTracker.Domain.Enums;

namespace JobTracker.UnitTests;

public class CareerCsvImporterTests
{
    private const string Header =
        ",,Empresa,Vaga,Cargo,Data Submissao,Data Rejeicao,Data Entrevista 1,Data Entrevista 2," +
        "Data Entrevista 3,Data Entrevista 4,Data Entrevista 5,Data Contratacao,Salario,Salario pedido," +
        "Localizacao,Tipo Presenca,Link Post,Link Empresa,Nº de Entrevistas,Estado Atual";

    [Fact]
    public void Parse_FindsHeaderAfterEmptyRows_AndImportsItems()
    {
        var csv = "\n\n" + Header + "\n" + DataRow("Acme", "Front-end Developer", "17/11/2026", "No Vácuo") + "\n";

        var items = CareerCsvImporter.Parse(csv);

        var item = Assert.Single(items);
        Assert.Equal("Acme", item.CompanyName);
        Assert.Equal("Front-end Developer", item.RoleTitle);
        Assert.Equal(new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero), item.AppliedAt);
        Assert.Equal(ApplicationStatus.Applied, item.Status);
    }

    [Fact]
    public void Parse_QuotedFieldWithComma_KeepsFullValue()
    {
        var row = ",,Contoso,\"Backend, Frontend & Fullstack Developers\",\"Backend, Frontend & Fullstack Developers\"," +
                  "30/10/2026,Sem resposta,Nao ocorreu,Nao ocorreu,Nao ocorreu,Nao ocorreu,Nao ocorreu," +
                  "Nao ocorreu,Nao divulgado,Nao perguntado,Lisbon,Híbrido,https://example.com/jobs/x,https://example.com,0,No Vácuo";
        var csv = Header + "\n" + row + "\n";

        var items = CareerCsvImporter.Parse(csv);

        var item = Assert.Single(items);
        Assert.Equal("Backend, Frontend & Fullstack Developers", item.RoleTitle);
        Assert.Equal(WorkModel.Hybrid, item.WorkModel);
        Assert.Equal(string.Empty, item.Source);
    }

    [Fact]
    public void Parse_RejectedRow_MapsStatusAndChangedAt()
    {
        var row = ",,Fabrikam,Junior Full Stack Developer,Junior Full Stack Developer," +
                  "12/11/2026,17/11/2026,Nao ocorreu,Nao ocorreu,Nao ocorreu,Nao ocorreu,Nao ocorreu," +
                  "Nao ocorreu,Nao divulgado,1300€ por mes,Portugal,Remoto,https://example.com/job,https://example.com,0,Rejeitado";
        var csv = Header + "\n" + row + "\n";

        var items = CareerCsvImporter.Parse(csv);

        var item = Assert.Single(items);
        Assert.Equal(ApplicationStatus.Rejected, item.Status);
        Assert.Equal(new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero), item.StatusChangedAt);
        Assert.Equal(WorkModel.Remote, item.WorkModel);
        Assert.Equal(string.Empty, item.SalaryRange);
        Assert.Equal("1300€ por mes", item.AskedSalaryRange);
        Assert.Equal(string.Empty, item.Source);
    }

    [Fact]
    public void Parse_InterviewRow_UsesFirstInterviewDate()
    {
        var row = ",,Northwind,Junior ERP Consultant,Junior ERP Consultant," +
                  "30/10/2026,Sem resposta,11/11/2026,19/11/2026,Nao ocorreu,Nao ocorreu,Nao ocorreu," +
                  "Nao ocorreu,Nao divulgado,1300€ por mes,Lisbon,Presencial,https://example.com/jobs/y,https://example.com,2,Em Entrevistas";
        var csv = Header + "\n" + row + "\n";

        var items = CareerCsvImporter.Parse(csv);

        var item = Assert.Single(items);
        Assert.Equal(ApplicationStatus.Interview, item.Status);
        Assert.Equal(new DateTimeOffset(2026, 11, 11, 0, 0, 0, TimeSpan.Zero), item.StatusChangedAt);
        Assert.Equal(WorkModel.OnSite, item.WorkModel);
        Assert.Equal("Junior ERP Consultant", item.RoleTitle);
        Assert.Equal("https://example.com/jobs/y", item.PostLink);
        Assert.Equal("https://example.com", item.CompanyWebsite);
        Assert.Equal(2, item.InterviewDates.Count);
        Assert.Equal(new DateTimeOffset(2026, 11, 11, 0, 0, 0, TimeSpan.Zero), item.InterviewDates[1]);
        Assert.Equal(new DateTimeOffset(2026, 11, 19, 0, 0, 0, TimeSpan.Zero), item.InterviewDates[2]);
    }

    [Fact]
    public void Parse_ConsideringRow_MapsStatus()
    {
        var csv = Header + "\n" + DataRow("Acme", "Dev", "17/11/2026", "A considerar") + "\n";

        var items = CareerCsvImporter.Parse(csv);

        var item = Assert.Single(items);
        Assert.Equal(ApplicationStatus.Considering, item.Status);
        Assert.Equal(new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero), item.AppliedAt);
    }

    [Fact]
    public void Parse_RowWithInvalidDate_UsesFallbackDate()
    {
        var row = ",,Company,Dev,Dev,not-a-date,Sem resposta,,,,,,,,,,,,,,No Vácuo";
        var csv = Header + "\n" + row + "\n" + DataRow("Valid", "Dev", "01/11/2026", "No Vácuo") + "\n";

        var items = CareerCsvImporter.Parse(csv);

        Assert.Equal(2, items.Count);
        var fallback = items.Single(item => item.CompanyName == "Company");
        Assert.True(fallback.AppliedAt > DateTimeOffset.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public void Parse_RowWithoutRole_UsesPlaceholder()
    {
        var row = ",,Tailspin,Nao divulgado,Nao divulgado,17/11/2026,Sem resposta," +
                  "Nao ocorreu,Nao ocorreu,Nao ocorreu,Nao ocorreu,Nao ocorreu," +
                  "Nao ocorreu,Nao divulgado,Nao perguntado,Lisbon,Híbrido," +
                  "https://example.com/jobs/x,https://example.com,0,No Vácuo";
        var csv = Header + "\n" + row + "\n";

        var items = CareerCsvImporter.Parse(csv);

        var item = Assert.Single(items);
        Assert.Equal("Tailspin", item.CompanyName);
        Assert.Equal("Nao especificado", item.RoleTitle);
    }

    [Fact]
    public void Parse_MissingHeader_ReturnsEmpty()
    {
        Assert.Empty(CareerCsvImporter.Parse("a,b,c\n1,2,3\n"));
    }

    [Fact]
    public void Parse_SetsRowNumberMatchingFileLine()
    {
        var csv = Header + "\n" +
                  DataRow("Acme", "Dev", "17/11/2026", "No Vácuo") + "\n" +
                  DataRow("Beta", "QA", "18/11/2026", "No Vácuo") + "\n";

        var items = CareerCsvImporter.Parse(csv);

        Assert.Equal(2, items[0].RowNumber);
        Assert.Equal(3, items[1].RowNumber);
    }

    private static string DataRow(string company, string role, string date, string state)
    {
        return $",,{company},{role},{role},{date},Sem resposta,Nao ocorreu,Nao ocorreu,Nao ocorreu," +
               $"Nao ocorreu,Nao ocorreu,Nao ocorreu,Nao divulgado,Nao perguntado,Lisbon,Híbrido," +
               $"https://example.com/jobs/z,https://example.com,0,{state}";
    }
}
