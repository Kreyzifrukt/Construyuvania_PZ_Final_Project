using HelpDeskLite.Models;
using HelpDeskLite.Storage;

namespace HelpDeskLite.Services;

// Містить правила роботи із заявками та не залежить від графічного інтерфейсу.
public sealed class TicketService
{
    private readonly ITicketRepository _repository;
    private readonly List<Ticket> _tickets;

    public TicketService(ITicketRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);

        _repository = repository;
        _tickets = repository.Load().Select(ticket => ticket.Copy()).ToList();
    }

    // Повертає копії заявок із необов'язковим пошуком і фільтром за статусом.
    public IReadOnlyList<Ticket> GetAll(string? searchText = null, TicketStatus? status = null)
    {
        IEnumerable<Ticket> query = _tickets;

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string normalizedSearch = searchText.Trim();

            query = query.Where(ticket =>
                ticket.Title.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                ticket.RequesterName.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase));
        }

        if (status.HasValue)
        {
            query = query.Where(ticket => ticket.Status == status.Value);
        }

        return query
            .OrderByDescending(ticket => ticket.CreatedAt)
            .Select(ticket => ticket.Copy())
            .ToList();
    }

    public Ticket? GetById(Guid id)
    {
        return _tickets.FirstOrDefault(ticket => ticket.Id == id)?.Copy();
    }

    public void Add(Ticket ticket)
    {
        Validate(ticket);

        DateTime now = DateTime.Now;
        Ticket newTicket = ticket.Copy();
        newTicket.Id = Guid.NewGuid();
        newTicket.Status = TicketStatus.New;
        newTicket.CreatedAt = now;
        newTicket.UpdatedAt = null;
        newTicket.History = [];
        newTicket.Comments = [];

        AddHistoryEntry(newTicket, "Створення", "Заявку створено.");
        Persist(_tickets.Append(newTicket));
    }

    public void Update(Ticket editedTicket)
    {
        Validate(editedTicket);

        Ticket? currentTicket = _tickets.FirstOrDefault(ticket => ticket.Id == editedTicket.Id);

        if (currentTicket is null)
        {
            throw new InvalidOperationException("Заявку не знайдено.");
        }

        Ticket updatedTicket = editedTicket.Copy();
        updatedTicket.CreatedAt = currentTicket.CreatedAt;
        updatedTicket.Status = currentTicket.Status;
        updatedTicket.History = currentTicket.History.Select(entry => entry.Copy()).ToList();
        updatedTicket.Comments = currentTicket.Comments.Select(comment => comment.Copy()).ToList();
        updatedTicket.UpdatedAt = DateTime.Now;

        AddHistoryEntry(updatedTicket, "Редагування", "Дані заявки оновлено.");

        IEnumerable<Ticket> updatedTickets = _tickets.Select(ticket =>
            ticket.Id == updatedTicket.Id ? updatedTicket : ticket);

        Persist(updatedTickets);
    }

    public void Delete(Guid id)
    {
        if (!_tickets.Any(ticket => ticket.Id == id))
        {
            return;
        }

        Persist(_tickets.Where(ticket => ticket.Id != id));
    }

    // Дозволяє лише логічні переходи між статусами заявки.
    public void ChangeStatus(Guid id, TicketStatus newStatus)
    {
        Ticket? currentTicket = _tickets.FirstOrDefault(ticket => ticket.Id == id);

        if (currentTicket is null)
        {
            throw new InvalidOperationException("Заявку не знайдено.");
        }

        if (currentTicket.Status == newStatus)
        {
            return;
        }

        bool isAllowedTransition = currentTicket.Status switch
        {
            TicketStatus.New => newStatus == TicketStatus.InProgress,
            TicketStatus.InProgress => newStatus == TicketStatus.Resolved,
            TicketStatus.Resolved => newStatus == TicketStatus.InProgress,
            _ => false
        };

        if (!isAllowedTransition)
        {
            throw new InvalidOperationException(
                "Недопустима зміна статусу. Перевірте поточний статус заявки.");
        }

        Ticket updatedTicket = currentTicket.Copy();
        TicketStatus previousStatus = currentTicket.Status;
        updatedTicket.Status = newStatus;
        updatedTicket.UpdatedAt = DateTime.Now;

        AddHistoryEntry(
            updatedTicket,
            "Зміна статусу",
            $"Статус змінено з «{GetStatusLabel(previousStatus)}» на «{GetStatusLabel(newStatus)}».",
            previousStatus,
            newStatus);

        IEnumerable<Ticket> updatedTickets = _tickets.Select(ticket =>
            ticket.Id == updatedTicket.Id ? updatedTicket : ticket);

        Persist(updatedTickets);
    }

    // Додає коментар та фіксує цю дію в історії заявки.
    public void AddComment(Guid ticketId, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Введіть текст коментаря.", nameof(text));
        }

        string normalizedText = text.Trim();

        if (normalizedText.Length > 1000)
        {
            throw new ArgumentException("Коментар не може містити понад 1000 символів.", nameof(text));
        }

        Ticket? currentTicket = _tickets.FirstOrDefault(ticket => ticket.Id == ticketId);

        if (currentTicket is null)
        {
            throw new InvalidOperationException("Заявку не знайдено.");
        }

        Ticket updatedTicket = currentTicket.Copy();
        updatedTicket.Comments.Add(new TicketComment
        {
            CreatedAt = DateTime.Now,
            Author = Environment.UserName,
            Text = normalizedText
        });
        updatedTicket.UpdatedAt = DateTime.Now;

        AddHistoryEntry(updatedTicket, "Додано коментар", "До заявки додано коментар.");

        IEnumerable<Ticket> updatedTickets = _tickets.Select(ticket =>
            ticket.Id == updatedTicket.Id ? updatedTicket : ticket);

        Persist(updatedTickets);
    }

    // Розраховує статистику на основі актуальних даних, не зберігаючи дублікати чисел.
    public TicketStatistics GetStatistics()
    {
        DateTime today = DateTime.Today;
        int resolvedCount = _tickets.Count(ticket => ticket.Status == TicketStatus.Resolved);

        return new TicketStatistics
        {
            TotalTickets = _tickets.Count,
            OpenTickets = _tickets.Count(ticket => ticket.Status != TicketStatus.Resolved),
            ResolvedTickets = resolvedCount,
            OverdueTickets = _tickets.Count(ticket =>
                ticket.Status != TicketStatus.Resolved &&
                ticket.Deadline.HasValue &&
                ticket.Deadline.Value.Date < today),
            LowPriorityTickets = _tickets.Count(ticket => ticket.Priority == TicketPriority.Low),
            MediumPriorityTickets = _tickets.Count(ticket => ticket.Priority == TicketPriority.Medium),
            HighPriorityTickets = _tickets.Count(ticket => ticket.Priority == TicketPriority.High)
        };
    }

    // Перевіряє обов'язкові поля та допустимі значення перед зміною заявки.
    private static void Validate(Ticket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);

        if (string.IsNullOrWhiteSpace(ticket.RequesterName))
        {
            throw new ArgumentException("Вкажіть ім'я заявника.");
        }

        if (string.IsNullOrWhiteSpace(ticket.Title))
        {
            throw new ArgumentException("Вкажіть коротку тему проблеми.");
        }

        if (ticket.RequesterName.Length > 80 ||
            ticket.Title.Length > 100 ||
            ticket.Description.Length > 1000)
        {
            throw new ArgumentException(
                "Перевірте довжину імені заявника, теми та опису заявки.");
        }

        if (!Enum.IsDefined(ticket.Category) || !Enum.IsDefined(ticket.Priority))
        {
            throw new ArgumentException("Виберіть допустиму категорію та пріоритет.");
        }
    }

    private static void AddHistoryEntry(
        Ticket ticket,
        string action,
        string details,
        TicketStatus? previousStatus = null,
        TicketStatus? newStatus = null)
    {
        ticket.History.Add(new TicketHistoryEntry
        {
            ChangedAt = DateTime.Now,
            ChangedBy = Environment.UserName,
            Action = action,
            Details = details,
            PreviousStatus = previousStatus,
            NewStatus = newStatus
        });
    }

    private static string GetStatusLabel(TicketStatus status)
    {
        return status switch
        {
            TicketStatus.New => "Нова",
            TicketStatus.InProgress => "У роботі",
            TicketStatus.Resolved => "Вирішена",
            _ => "Невідомий"
        };
    }

    // Зберігає новий стан до заміни поточного списку в пам'яті.
    private void Persist(IEnumerable<Ticket> tickets)
    {
        List<Ticket> snapshot = tickets.Select(ticket => ticket.Copy()).ToList();

        _repository.Save(snapshot);

        _tickets.Clear();
        _tickets.AddRange(snapshot);
    }
}
