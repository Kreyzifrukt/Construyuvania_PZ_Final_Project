using HelpDeskLite.Models;
using HelpDeskLite.Storage;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HelpDeskLite.Tests;

[TestClass]
public sealed class SqliteTicketRepositoryTests
{
    [TestMethod]
    public void SaveAndLoad_PreservesTicketHistoryAndComments()
    {
        string folder = Path.Combine(Path.GetTempPath(), "HelpDeskLiteTests", Guid.NewGuid().ToString("N"));
        string databasePath = Path.Combine(folder, "helpdesk.db");

        try
        {
            var repository = new SqliteTicketRepository(databasePath);
            var ticket = new Ticket
            {
                RequesterName = "Олена",
                Title = "Не працює мережа",
                Description = "Немає доступу до локальної мережі.",
                Category = TicketCategory.Network,
                Priority = TicketPriority.High,
                Status = TicketStatus.InProgress,
                Deadline = DateTime.Today.AddDays(1),
                History = [new TicketHistoryEntry
                {
                    ChangedBy = "tester",
                    Action = "Створення",
                    Details = "Заявку створено."
                }],
                Comments = [new TicketComment
                {
                    Author = "tester",
                    Text = "Перевірено кабель."
                }]
            };

            repository.Save([ticket]);
            Ticket loaded = repository.Load().Single();

            Assert.AreEqual(ticket.Id, loaded.Id);
            Assert.AreEqual(ticket.Title, loaded.Title);
            Assert.AreEqual(ticket.Deadline, loaded.Deadline);
            Assert.AreEqual("Створення", loaded.History.Single().Action);
            Assert.AreEqual("Перевірено кабель.", loaded.Comments.Single().Text);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    [TestMethod]
    public void Constructor_ImportsExistingJsonDataOnlyWhenDatabaseIsEmpty()
    {
        string folder = Path.Combine(Path.GetTempPath(), "HelpDeskLiteTests", Guid.NewGuid().ToString("N"));
        string databasePath = Path.Combine(folder, "helpdesk.db");
        string jsonPath = Path.Combine(folder, "tickets.json");

        try
        {
            Directory.CreateDirectory(folder);
            var oldTicket = new Ticket
            {
                RequesterName = "Іван",
                Title = "Стара заявка",
                Description = "Дані зі старої версії."
            };
            new JsonTicketRepository(jsonPath).Save([oldTicket]);

            var repository = new SqliteTicketRepository(databasePath, jsonPath);
            Ticket imported = repository.Load().Single();

            Assert.AreEqual(oldTicket.Id, imported.Id);
            Assert.AreEqual(oldTicket.Title, imported.Title);

            // Повторне створення репозиторію не повинно дублювати чи перезаписувати дані.
            var reopenedRepository = new SqliteTicketRepository(databasePath, jsonPath);
            Assert.AreEqual(1, reopenedRepository.Load().Count);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    [TestMethod]
    public void Save_ReplacesExistingDataWithoutLeavingOldTickets()
    {
        string folder = Path.Combine(Path.GetTempPath(), "HelpDeskLiteTests", Guid.NewGuid().ToString("N"));
        string databasePath = Path.Combine(folder, "helpdesk.db");

        try
        {
            var repository = new SqliteTicketRepository(databasePath);
            repository.Save([new Ticket { Title = "Стара заявка", RequesterName = "Тест" }]);
            repository.Save([new Ticket { Title = "Нова заявка", RequesterName = "Тест" }]);

            CollectionAssert.AreEqual(
                new[] { "Нова заявка" },
                repository.Load().Select(ticket => ticket.Title).ToArray());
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
