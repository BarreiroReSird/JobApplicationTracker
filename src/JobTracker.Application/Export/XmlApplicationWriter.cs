using System.Xml.Linq;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Export;

public static class XmlApplicationWriter
{
    public static string Write(IEnumerable<JobApplication> apps)
    {
        var root = new XElement("Applications");
        foreach (var app in apps)
        {
            var element = new XElement("Application");
            var values = ExportService.ApplicationRow(app);
            for (var i = 0; i < ExportService.ApplicationFields.Length; i++)
            {
                element.Add(new XElement(ExportService.ApplicationFields[i], values[i]));
            }

            root.Add(element);
        }

        var document = new XDocument(new XDeclaration("1.0", "utf-8", null), root);
        return document.ToString();
    }
}
