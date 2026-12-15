using HelpDeskLite.Models;
using HelpDeskLite.Services;
using HelpDeskLite.Storage;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HelpDeskLite.Tests;

[TestClass]
public sealed class TicketServiceTests
{
    [TestMethod]
    public void Add_CreatesTicketWithNewStatusAndGeneratedId()
    {
        TicketService service = CreateService();
        Ticket input = CreateTicket();

        service.Add(input);

        Ticket savedTicket = service.GetAll().Single();

        Assert.AreNotEqual(Guid.Empty, savedTicket.Id);
        Assert.AreNotEqual(input.Id, savedTicket.Id);
        Assert.AreEqual(TicketStatus.New, savedTicket.Status);
        Assert.AreEqual("Комп'ютер не запускається", savedTicket.Title);
    }

    [TestMethod]
    public void Add_RecordsCreationHistoryWithCurrentWindowsUser()
    {
        TicketService service = CreateService();

        service.Add(CreateTicket());

        Ticket savedTicket = service.GetAll().Single();
        TicketHistoryEntry entry = savedTicket.History.Single();

        Assert.AreEqual("Створення", entry.Action);
        Assert.AreEqual(Environment.UserName, entry.ChangedBy);
        Assert.IsTrue(entry.Details.Contains("створ", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public void Add_RejectsEmptyRequesterName()
    {
        TicketService service = CreateService();
        Ticket ticket = CreateTicket();
        ticket.RequesterName = " ";

        Assert.ThrowsExactly<ArgumentException>(() => service.Add(ticket));
        Assert.AreEqual(0, service.GetAll().Count);
    }

    [TestMethod]
    public void Add_RejectsEmptyTitle()
    {
        TicketService service = CreateService();
        Ticket ticket = CreateTicket();
        ticket.Title = string.Empty;

        Assert.ThrowsExactly<ArgumentException>(() => service.Add(ticket));
        Assert.AreEqual(0, service.GetAll().Count);
    }

    [TestMethod]
    public void Add_RejectsDescriptionLongerThanOneThousandCharacters()
    {
        TicketService service = CreateService();
        Ticket ticket = CreateTicket();
        ticket.Description = new string('x', 1001);

        Assert.ThrowsExactly<ArgumentException>(() => service.Add(ticket));
        Assert.AreEqual(0, service.GetAll().Count);
    }

    [TestMethod]
    public void ChangeStatus_AllowsValidStatusSequence()
    {
        TicketService service = CreateService();
        service.Add(CreateTicket());
        Guid id = service.GetAll().Single().Id;

        service.ChangeStatus(id, TicketStatus.InProgress);
        service.ChangeStatus(id, TicketStatus.Resolved);
        service.ChangeStatus(id, TicketStatus.InProgress);

        Assert.AreEqual(TicketStatus.InProgress, service.GetById(id)!.Status);
    }

    [TestMethod]
    public void ChangeStatus_RecordsPreviousAndNewStatus()
    {
        TicketService service = CreateService();
        service.Add(CreateTicket());
        Guid id = service.GetAll().Single().Id;

        service.ChangeStatus(id, TicketStatus.InProgress);

        TicketHistoryEntry entry = service.GetById(id)!.History.Last();
        Assert.AreEqual("Зміна статусу", entry.Action);
        Assert.AreEqual(TicketStatus.New, entry.PreviousStatus);
        Assert.AreEqual(TicketStatus.InProgress, entry.NewStatus);
        Assert.AreEqual(Environment.UserName, entry.ChangedBy);
    }

    [TestMethod]
    public void ChangeStatus_RejectsSkippingInProgress()
    {
        TicketService service = CreateService();
        service.Add(CreateTicket());
        Guid id = service.GetAll().Single().Id;

        Assert.ThrowsExactly<InvalidOperationException>(
            () => service.ChangeStatus(id, TicketStatus.Resolved));

        Assert.AreEqual(TicketStatus.New, service.GetById(id)!.Status);
    }

    [TestMethod]
    public void ChangeStatus_RejectsMovingInProgressTicketBackToNew()
    {
        TicketService service = CreateService();
        service.Add(CreateTicket());
        Guid id = service.GetAll().Single().Id;
        service.ChangeStatus(id, TicketStatus.InProgress);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => service.ChangeStatus(id, TicketStatus.New));

        Assert.AreEqual(TicketStatus.InProgress, service.GetById(id)!.Status);
    }

    [TestMethod]
    public void Update_ChangesDetailsButPreservesStatusAndCreationDate()
    {
        TicketService service = CreateService();
        service.Add(CreateTicket());

        Ticket original = service.GetAll().Single();
        service.ChangeStatus(original.Id, TicketStatus.InProgress);

        Ticket edited = service.GetById(original.Id)!;
        edited.Title = "Нова тема";
        edited.Priority = TicketPriority.High;
        edited.Status = TicketStatus.Resolved;

        service.Update(edited);

        Ticket updated = service.GetById(original.Id)!;

        Assert.AreEqual("Нова тема", updated.Title);
        Assert.AreEqual(TicketPriority.High, updated.Priority);
        Assert.AreEqual(TicketStatus.InProgress, updated.Status);
        Assert.AreEqual(original.CreatedAt, updated.CreatedAt);
        Assert.IsNotNull(updated.UpdatedAt);
    }

    [TestMethod]
    public void Update_AddsHistoryEntryAndPreservesExistingComments()
    {
        TicketService service = CreateService();
        service.Add(CreateTicket());
        Ticket created = service.GetAll().Single();
        service.AddComment(created.Id, "Перевірено кабель.");

        Ticket edited = service.GetById(created.Id)!;
        edited.Title = "Оновлена тема";
        service.Update(edited);

        Ticket updated = service.GetById(created.Id)!;
        Assert.AreEqual("Редагування", updated.History.Last().Action);
        Assert.AreEqual(1, updated.Comments.Count);
        Assert.AreEqual("Перевірено кабель.", updated.Comments[0].Text);
    }

    [TestMethod]
    public void AddComment_StoresTextAuthorAndTimestamp()
    {
        TicketService service = CreateService();
        service.Add(CreateTicket());
        Guid id = service.GetAll().Single().Id;

        service.AddComment(id, "Перевірено мережеве підключення.");

        TicketComment comment = service.GetById(id)!.Comments.Single();
        Assert.AreEqual("Перевірено мережеве підключення.", comment.Text);
        Assert.AreEqual(Environment.UserName, comment.Author);
        Assert.IsTrue(comment.CreatedAt <= DateTime.Now);
        Assert.AreEqual("Додано коментар", service.GetById(id)!.History.Last().Action);
    }

    [TestMethod]
    public void AddComment_RejectsEmptyText()
    {
        TicketService service = CreateService();
        service.Add(CreateTicket());
        Guid id = service.GetAll().Single().Id;

        Assert.ThrowsExactly<ArgumentException>(() => service.AddComment(id, "  "));
    }

    [TestMethod]
    public void GetStatistics_CountsOpenResolvedOverdueAndPriorities()
    {
        TicketService service = CreateService();

        Ticket overdue = CreateTicket();
        overdue.Deadline = DateTime.Today.AddDays(-1);
        overdue.Priority = TicketPriority.High;
        service.Add(overdue);

        Ticket resolved = CreateTicket();
        resolved.RequesterName = "Олена";
        resolved.Deadline = DateTime.Today.AddDays(-2);
        resolved.Priority = TicketPriority.Low;
        service.Add(resolved);
        Guid resolvedId = service.GetAll().Single(ticket => ticket.RequesterName == "Олена").Id;
        service.ChangeStatus(resolvedId, TicketStatus.InProgress);
        service.ChangeStatus(resolvedId, TicketStatus.Resolved);

        TicketStatistics statistics = service.GetStatistics();

        Assert.AreEqual(2, statistics.TotalTickets);
        Assert.AreEqual(1, statistics.OpenTickets);
        Assert.AreEqual(1, statistics.ResolvedTickets);
        Assert.AreEqual(1, statistics.OverdueTickets);
        Assert.AreEqual(1, statistics.HighPriorityTickets);
        Assert.AreEqual(1, statistics.LowPriorityTickets);
        Assert.AreEqual(0, statistics.MediumPriorityTickets);
    }

    [TestMethod]
    public void GetById_ReturnsDeepCopyOfHistoryAndComments()
    {
        TicketService service = CreateService();
        service.Add(CreateTicket());
        Guid id = service.GetAll().Single().Id;
        service.AddComment(id, "Початковий коментар.");

        Ticket copy = service.GetById(id)!;
        copy.History.Clear();
        copy.Comments[0].Text = "Змінений коментар";

        Ticket stored = service.GetById(id)!;
        Assert.IsTrue(stored.History.Count > 0);
        Assert.AreEqual("Початковий коментар.", stored.Comments[0].Text);
    }

    [TestMethod]
    public void GetAll_FiltersBySearchTextAndStatus()
    {
        TicketService service = CreateService();

        service.Add(CreateTicket());
        service.Add(new Ticket
        {
            RequesterName = "Олена",
            Title = "Проблема з мережею",
            Category = TicketCategory.Network,
            Priority = TicketPriority.Low
        });

        Ticket[] allTickets = service.GetAll().ToArray();
        Guid networkTicketId = allTickets.Single(ticket => ticket.RequesterName == "Олена").Id;
        service.ChangeStatus(networkTicketId, TicketStatus.InProgress);

        IReadOnlyList<Ticket> filteredTickets = service.GetAll("мережею", TicketStatus.InProgress);

        Assert.AreEqual(1, filteredTickets.Count);
        Assert.AreEqual("Проблема з мережею", filteredTickets[0].Title);
    }

    [TestMethod]
    public void Delete_RemovesTicket()
    {
        TicketService service = CreateService();
        service.Add(CreateTicket());
        Guid id = service.GetAll().Single().Id;

        service.Delete(id);

        Assert.AreEqual(0, service.GetAll().Count);
        Assert.IsNull(service.GetById(id));
    }

    [TestMethod]
    public void GetById_ReturnsCopyInsteadOfChangingStoredTicket()
    {
        TicketService service = CreateService();
        service.Add(CreateTicket());
        Ticket copy = service.GetAll().Single();

        copy.Title = "Змінено без виклику Update";

        Assert.AreEqual("Комп'ютер не запускається", service.GetAll().Single().Title);
    }

    private static TicketService CreateService()
    {
        return new TicketService(new InMemoryTicketRepository());
    }

    private static Ticket CreateTicket()
    {
        return new Ticket
        {
            RequesterName = "Іван",
            Title = "Комп'ютер не запускається",
            Description = "Після натискання кнопки живлення комп'ютер не реагує.",
            Category = TicketCategory.Hardware,
            Priority = TicketPriority.Medium
        };
    }

    // Просте тестове сховище, яке не створює файлів на диску.
    private sealed class InMemoryTicketRepository : ITicketRepository
    {
        private List<Ticket> _tickets = [];

        public List<Ticket> Load()
        {
            return _tickets.Select(ticket => ticket.Copy()).ToList();
        }

        public void Save(IReadOnlyCollection<Ticket> tickets)
        {
            _tickets = tickets.Select(ticket => ticket.Copy()).ToList();
        }
    }
}
