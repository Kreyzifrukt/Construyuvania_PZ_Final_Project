using HelpDeskLite.Models;
using HelpDeskLite.Storage;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HelpDeskLite.Tests;

[TestClass]
public sealed class JsonTicketRepositoryTests
{
    [TestMethod]
    public void SaveAndLoad_PreservesTicketData()
    {
        string testFolder = Path.Combine(
            Path.GetTempPath(),
            "HelpDeskLiteTests",
            Guid.NewGuid().ToString("N"));

        string filePath = Path.Combine(testFolder, "tickets.json");

        try
        {
            var repository = new JsonTicketRepository(filePath);
            var originalTicket = new Ticket
            {
                RequesterName = "Марія",
                Title = "Не працює принтер",
                Description = "Принтер не друкує документи.",
                Category = TicketCategory.Hardware,
                Priority = TicketPriority.High,
                Status = TicketStatus.InProgress
            };

            repository.Save([originalTicket]);

            List<Ticket> loadedTickets = repository.Load();

            Assert.AreEqual(1, loadedTickets.Count);
            Assert.AreEqual(originalTicket.Id, loadedTickets[0].Id);
            Assert.AreEqual(originalTicket.RequesterName, loadedTickets[0].RequesterName);
            Assert.AreEqual(originalTicket.Title, loadedTickets[0].Title);
            Assert.AreEqual(originalTicket.Description, loadedTickets[0].Description);
            Assert.AreEqual(originalTicket.Category, loadedTickets[0].Category);
            Assert.AreEqual(originalTicket.Priority, loadedTickets[0].Priority);
            Assert.AreEqual(originalTicket.Status, loadedTickets[0].Status);
        }
        finally
        {
            if (Directory.Exists(testFolder))
            {
                Directory.Delete(testFolder, recursive: true);
            }
        }
    }

    [TestMethod]
    public void Load_ReturnsEmptyListWhenFileDoesNotExist()
    {
        string filePath = Path.Combine(
            Path.GetTempPath(),
            "HelpDeskLiteTests",
            Guid.NewGuid().ToString("N"),
            "missing.json");

        var repository = new JsonTicketRepository(filePath);

        Assert.AreEqual(0, repository.Load().Count);
    }

    [TestMethod]
    public void Load_ReportsInvalidJsonWithHelpfulException()
    {
        string testFolder = Path.Combine(
            Path.GetTempPath(),
            "HelpDeskLiteTests",
            Guid.NewGuid().ToString("N"));

        string filePath = Path.Combine(testFolder, "tickets.json");

        try
        {
            Directory.CreateDirectory(testFolder);
            File.WriteAllText(filePath, "{ this is not valid JSON }");

            var repository = new JsonTicketRepository(filePath);

            Assert.ThrowsException<InvalidDataException>(() => repository.Load());
        }
        finally
        {
            if (Directory.Exists(testFolder))
            {
                Directory.Delete(testFolder, recursive: true);
            }
        }
    }
}
