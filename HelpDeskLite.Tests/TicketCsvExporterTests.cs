using System.Text;
using HelpDeskLite.Models;
using HelpDeskLite.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HelpDeskLite.Tests;

[TestClass]
public sealed class TicketCsvExporterTests
{
    [TestMethod]
    public void Export_WritesUtf8BomAndEscapesCsvFields()
    {
        string folder = Path.Combine(Path.GetTempPath(), "HelpDeskLiteTests", Guid.NewGuid().ToString("N"));
        string filePath = Path.Combine(folder, "tickets.csv");

        try
        {
            Directory.CreateDirectory(folder);
            var ticket = new Ticket
            {
                RequesterName = "Іван",
                Title = "Помилка, \"важлива\"",
                Description = "Перший рядок\nДругий рядок",
                Category = TicketCategory.Hardware,
                Priority = TicketPriority.High,
                Status = TicketStatus.InProgress
            };

            TicketCsvExporter.Export([ticket], filePath);

            byte[] bytes = File.ReadAllBytes(filePath);
            string csv = File.ReadAllText(filePath, Encoding.UTF8);

            CollectionAssert.AreEqual(Encoding.UTF8.GetPreamble(), bytes.Take(3).ToArray());
            StringAssert.Contains(csv, "\"Помилка, \"\"важлива\"\"\"");
            StringAssert.Contains(csv, "\"Перший рядок\nДругий рядок\"");
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }
}
