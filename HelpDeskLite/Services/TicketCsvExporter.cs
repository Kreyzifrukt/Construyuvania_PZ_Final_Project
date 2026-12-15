using System.Globalization;
using System.Text;
using HelpDeskLite.Models;

namespace HelpDeskLite.Services;

// Експортує список заявок у CSV без сторонніх бібліотек.
public static class TicketCsvExporter
{
    public static void Export(IEnumerable<Ticket> tickets, string filePath)
    {
        ArgumentNullException.ThrowIfNull(tickets);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var csv = new StringBuilder();

        csv.AppendLine("Ідентифікатор;Заявник;Тема;Опис;Категорія;Пріоритет;Статус;Створено;Оновлено;Дедлайн;Коментарів");

        foreach (Ticket ticket in tickets)
        {
            string[] values =
            [
                ticket.Id.ToString(),
                ticket.RequesterName,
                ticket.Title,
                ticket.Description,
                GetCategoryLabel(ticket.Category),
                GetPriorityLabel(ticket.Priority),
                GetStatusLabel(ticket.Status),
                ticket.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                ticket.UpdatedAt?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) ?? string.Empty,
                ticket.Deadline?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty,
                ticket.Comments.Count.ToString(CultureInfo.InvariantCulture)
            ];

            csv.AppendLine(string.Join(";", values.Select(EscapeField)));
        }

        File.WriteAllText(filePath, csv.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    // Кавички захищають роздільники й переноси рядків усередині значень.
    private static string EscapeField(string value)
    {
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private static string GetCategoryLabel(TicketCategory category)
    {
        return category switch
        {
            TicketCategory.Software => "Програмне забезпечення",
            TicketCategory.Hardware => "Обладнання",
            TicketCategory.Network => "Мережа",
            _ => "Інше"
        };
    }

    private static string GetPriorityLabel(TicketPriority priority)
    {
        return priority switch
        {
            TicketPriority.Low => "Низький",
            TicketPriority.Medium => "Середній",
            TicketPriority.High => "Високий",
            _ => "Невідомий"
        };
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
}
