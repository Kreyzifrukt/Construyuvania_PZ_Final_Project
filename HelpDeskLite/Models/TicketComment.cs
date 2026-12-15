namespace HelpDeskLite.Models;

// Коментар користувача до заявки.
public sealed class TicketComment
{
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string Author { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public TicketComment Copy()
    {
        return new TicketComment
        {
            CreatedAt = CreatedAt,
            Author = Author,
            Text = Text
        };
    }
}
