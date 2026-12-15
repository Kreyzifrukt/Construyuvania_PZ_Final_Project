using HelpDeskLite.Models;
using HelpDeskLite.Storage;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HelpDeskLite.Tests;

[TestClass]
public sealed class JsonTicketRepositoryTests
{
    [TestMethod]
    public void SaveAndLoad_PreservesTicketDataAndNewFields()
    {
        string testFolder = Path.Combine(Path.GetTempPath(), "HelpDeskLiteTests", Guid.NewGuid().ToString("N"));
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
                Status = TicketStatus.InProgress,
                Deadline = DateTime.Today.AddDays(2),
                History = [new TicketHistoryEntry { ChangedBy = "tester", Action = "Створення", Details = "Заявку створено." }],
                Comments = [new TicketComment { Author = "tester", Text = "Перевірено підключення." }]
            };

            repository.Save([originalTicket]);
            Ticket loaded = repository.Load().Single();

            Assert.AreEqual(originalTicket.Id, loaded.Id);
            Assert.AreEqual(originalTicket.Deadline, loaded.Deadline);
            Assert.AreEqual("Створення", loaded.History.Single().Action);
            Assert.AreEqual("Перевірено підключення.", loaded.Comments.Single().Text);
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
    public void Load_UsesDefaultCollectionsWhenOlderJsonDoesNotContainNewFields()
    {
        string testFolder = Path.Combine(Path.GetTempPath(), "HelpDeskLiteTests", Guid.NewGuid().ToString("N"));
        string filePath = Path.Combine(testFolder, "tickets.json");

        try
        {
            Directory.CreateDirectory(testFolder);
            File.WriteAllText(filePath,
                """
                [
                  {
                    "Id": "11111111-1111-1111-1111-111111111111",
                    "RequesterName": "Марія",
                    "Title": "Стара заявка",
                    "Description": "Дані зі старої версії.",
                    "Category": 1,
                    "Priority": 1,
                    "Status": 0,
                    "CreatedAt": "2026-12-01T10:00:00"
                  }
                ]
                """);

            var repository = new JsonTicketRepository(filePath);
            Ticket loaded = repository.Load().Single();

            Assert.IsNull(loaded.Deadline);
            Assert.AreEqual(0, loaded.History.Count);
            Assert.AreEqual(0, loaded.Comments.Count);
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
        string filePath = Path.Combine(Path.GetTempPath(), "HelpDeskLiteTests", Guid.NewGuid().ToString("N"), "missing.json");
        var repository = new JsonTicketRepository(filePath);
        Assert.AreEqual(0, repository.Load().Count);
    }

    [TestMethod]
    public void Load_ReportsInvalidJsonWithHelpfulException()
    {
        string testFolder = Path.Combine(Path.GetTempPath(), "HelpDeskLiteTests", Guid.NewGuid().ToString("N"));
        string filePath = Path.Combine(testFolder, "tickets.json");

        try
        {
            Directory.CreateDirectory(testFolder);
            File.WriteAllText(filePath, "{ this is not valid JSON }");
            var repository = new JsonTicketRepository(filePath);
            Assert.ThrowsExactly<InvalidDataException>(() => repository.Load());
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
