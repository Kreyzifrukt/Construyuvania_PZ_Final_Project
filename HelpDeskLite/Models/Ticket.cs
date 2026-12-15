namespace HelpDeskLite.Models;

// Модель однієї заявки до технічної підтримки.
public sealed class Ticket
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string RequesterName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public TicketCategory Category { get; set; }

    public TicketPriority Priority { get; set; }

    public TicketStatus Status { get; set; } = TicketStatus.New;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? UpdatedAt { get; set; }

    // Повертає копію, щоб зовнішній код не змінював внутрішні дані сервісу напряму.
    public Ticket Copy()
    {
        return new Ticket
        {
            Id = Id,
            RequesterName = RequesterName,
            Title = Title,
            Description = Description,
            Category = Category,
            Priority = Priority,
            Status = Status,
            CreatedAt = CreatedAt,
            UpdatedAt = UpdatedAt
        };
    }
}
