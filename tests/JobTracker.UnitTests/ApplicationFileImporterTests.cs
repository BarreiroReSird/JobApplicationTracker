using System.IO.Compression;
using System.Text;
using ClosedXML.Excel;
using JobTracker.Application.Import;
using JobTracker.Domain.Enums;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace JobTracker.UnitTests;

public class ApplicationFileImporterTests
{
    private static readonly DateTimeOffset ExpectedApplied = new(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Import_Csv_ReadsPortugueseHeaders()
    {
        const string csv =
            "Empresa,Vaga,Cargo,Data Submissao,Estado Atual\n" +
            "Acme,Front-end Developer,Front-end Developer,17/11/2026,No Vácuo\n";

        var items = ImportFromText(csv, "apps.csv");

        var item = Assert.Single(items);
        Assert.Equal("Acme", item.CompanyName);
        Assert.Equal(ExpectedApplied, item.AppliedAt);
    }

    [Fact]
    public void Import_Csv_ReadsTechStackContractMonthsAndNotes()
    {
        const string csv =
            "Empresa,Vaga,Cargo,Data Submissao,Stack,Meses,Notas\n" +
            "Acme,Dev,Dev,17/11/2026,C#;.NET,12,Referred by a friend\n";

        var items = ImportFromText(csv, "apps.csv");

        var item = Assert.Single(items);
        Assert.Equal("C#;.NET", item.TechStack);
        Assert.Equal(12, item.ContractMonths.GetValueOrDefault());
        Assert.Equal("Referred by a friend", item.Notes);
    }

    [Fact]
    public void Import_Tsv_ReadsTabSeparatedContent()
    {
        const string tsv =
            "Empresa\tVaga\tCargo\tData Submissao\tEstado Atual\n" +
            "Acme\tDev\tDev\t17/11/2026\tRejeitado\n";

        var items = ImportFromText(tsv, "apps.tsv");

        var item = Assert.Single(items);
        Assert.Equal("Acme", item.CompanyName);
        Assert.Equal(ApplicationStatus.Rejected, item.Status);
    }

    [Fact]
    public void Import_Html_ReadsFirstMatchingTable()
    {
        const string html = """
            <html><body>
            <table>
              <tr><th>Empresa</th><th>Vaga</th><th>Cargo</th><th>Data Submissao</th><th>Estado Atual</th></tr>
              <tr><td>Globex</td><td>Developer</td><td>Developer</td><td>17/11/2026</td><td>Em Entrevistas</td></tr>
            </table>
            </body></html>
            """;

        var items = ImportFromText(html, "apps.html");

        var item = Assert.Single(items);
        Assert.Equal("Globex", item.CompanyName);
        Assert.Equal(ApplicationStatus.Interview, item.Status);
    }

    [Fact]
    public void Import_Xlsx_ReadsWorkbookRows()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Candidaturas");
        sheet.Cell(1, 1).Value = "Empresa";
        sheet.Cell(1, 2).Value = "Vaga";
        sheet.Cell(1, 3).Value = "Cargo";
        sheet.Cell(1, 4).Value = "Data Submissao";
        sheet.Cell(1, 5).Value = "Estado Atual";
        sheet.Cell(2, 1).Value = "Initech";
        sheet.Cell(2, 2).Value = "Developer";
        sheet.Cell(2, 3).Value = "Developer";
        sheet.Cell(2, 4).Value = new DateTime(2026, 11, 17);
        sheet.Cell(2, 5).Value = "Rejeitado";

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var items = ApplicationFileImporter.Import(stream, "apps.xlsx");

        var item = Assert.Single(items);
        Assert.Equal("Initech", item.CompanyName);
        Assert.Equal(ApplicationStatus.Rejected, item.Status);
        Assert.Equal(ExpectedApplied, item.AppliedAt);
    }

    [Fact]
    public void Import_Ods_ReadsContentXml()
    {
        using var stream = CreateOds();

        var items = ApplicationFileImporter.Import(stream, "apps.ods");

        var item = Assert.Single(items);
        Assert.Equal("Umbrella", item.CompanyName);
        Assert.Equal(ExpectedApplied, item.AppliedAt);
    }

    [Fact]
    public void Import_Xlsx_PicksWorksheetWithMostApplications()
    {
        using var workbook = new XLWorkbook();
        var dashboard = workbook.AddWorksheet("Dashboard");
        dashboard.Cell(1, 1).Value = "Painel de Acompanhamento";
        dashboard.Cell(2, 1).Value = "Total Candidaturas";
        dashboard.Cell(2, 2).Value = 56;

        var vagas = workbook.AddWorksheet("Vagas");
        vagas.Cell(3, 3).Value = "Empresa";
        vagas.Cell(3, 4).Value = "Vaga";
        vagas.Cell(3, 5).Value = "Cargo";
        vagas.Cell(3, 6).Value = "Data Submissao";
        vagas.Cell(3, 7).Value = "Estado Atual";
        vagas.Cell(4, 3).Value = "Adatum";
        vagas.Cell(4, 4).Value = ".NET Developer";
        vagas.Cell(4, 5).Value = ".NET Developer";
        vagas.Cell(4, 6).Value = new DateTime(2026, 12, 7);
        vagas.Cell(4, 7).Value = "No Vácuo";

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var items = ApplicationFileImporter.Import(stream, "Carreira.xlsx");

        var item = Assert.Single(items);
        Assert.Equal("Adatum", item.CompanyName);
    }

    [Fact]
    public void Import_Pdf_ReadsColumnsFromWordPositions()
    {
        using var stream = CreatePdf();

        var items = ApplicationFileImporter.Import(stream, "apps.pdf");

        var item = Assert.Single(items);
        Assert.Equal("Wayne Enterprises", item.CompanyName);
        Assert.Equal(ExpectedApplied, item.AppliedAt);
    }

    private static List<JobTracker.Application.Models.ImportedApplication> ImportFromText(string content, string fileName)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
        return ApplicationFileImporter.Import(stream, fileName);
    }

    private static Stream CreateOds()
    {
        const string content = """
            <?xml version="1.0" encoding="UTF-8"?>
            <office:document-content
                xmlns:office="urn:oasis:names:tc:opendocument:xmlns:office:1.0"
                xmlns:table="urn:oasis:names:tc:opendocument:xmlns:table:1.0"
                xmlns:text="urn:oasis:names:tc:opendocument:xmlns:text:1.0">
              <office:body>
                <office:spreadsheet>
                  <table:table table:name="Candidaturas">
                    <table:table-row>
                      <table:table-cell office:value-type="string"><text:p>Empresa</text:p></table:table-cell>
                      <table:table-cell office:value-type="string"><text:p>Vaga</text:p></table:table-cell>
                      <table:table-cell office:value-type="string"><text:p>Cargo</text:p></table:table-cell>
                      <table:table-cell office:value-type="string"><text:p>Data Submissao</text:p></table:table-cell>
                      <table:table-cell office:value-type="string"><text:p>Estado Atual</text:p></table:table-cell>
                    </table:table-row>
                    <table:table-row>
                      <table:table-cell office:value-type="string"><text:p>Umbrella</text:p></table:table-cell>
                      <table:table-cell office:value-type="string"><text:p>Developer</text:p></table:table-cell>
                      <table:table-cell office:value-type="string"><text:p>Developer</text:p></table:table-cell>
                      <table:table-cell office:value-type="date" office:date-value="2026-11-17"/>
                      <table:table-cell office:value-type="string"><text:p>Rejeitado</text:p></table:table-cell>
                    </table:table-row>
                  </table:table>
                </office:spreadsheet>
              </office:body>
            </office:document-content>
            """;

        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = archive.CreateEntry("content.xml");
            using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
            writer.Write(content);
        }

        stream.Position = 0;
        return stream;
    }

    private static Stream CreatePdf()
    {
        var builder = new PdfDocumentBuilder();
        var page = builder.AddPage(PageSize.A4);
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);

        page.AddText("Empresa", 12, new PdfPoint(20, 800), font);
        page.AddText("Data Submissao", 12, new PdfPoint(150, 800), font);
        page.AddText("Cargo", 12, new PdfPoint(320, 800), font);
        page.AddText("Estado Atual", 12, new PdfPoint(470, 800), font);

        page.AddText("Wayne Enterprises", 12, new PdfPoint(20, 780), font);
        page.AddText("17/11/2026", 12, new PdfPoint(150, 780), font);
        page.AddText("Developer", 12, new PdfPoint(320, 780), font);
        page.AddText("Rejeitado", 12, new PdfPoint(470, 780), font);

        var bytes = builder.Build();
        return new MemoryStream(bytes);
    }
}
