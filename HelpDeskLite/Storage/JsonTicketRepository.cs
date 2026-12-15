using System.Text.Json;
using HelpDeskLite.Models;

namespace HelpDeskLite.Storage;

// Реалізація сховища заявок у форматі JSON.
public sealed class JsonTicketRepository : ITicketRepository
{
    private readonly string _filePath;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public JsonTicketRepository(string filePath)
    {
        _filePath = filePath;
    }

    // Якщо файл ще не створено, повертаємо порожній список.
    public List<Ticket> Load()
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        string json = File.ReadAllText(_filePath);

        return JsonSerializer.Deserialize<List<Ticket>>(json, _jsonOptions) ?? [];
    }

    // Спочатку записуємо тимчасовий файл, а потім замінюємо основний.
    public void Save(IReadOnlyCollection<Ticket> tickets)
    {
        string? directory = Path.GetDirectoryName(_filePath);

        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string temporaryFilePath = _filePath + ".tmp";
        string json = JsonSerializer.Serialize(tickets, _jsonOptions);

        File.WriteAllText(temporaryFilePath, json);
        File.Move(temporaryFilePath, _filePath, overwrite: true);
    }
}
