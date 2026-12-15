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
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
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

        try
        {
            return JsonSerializer.Deserialize<List<Ticket>>(json, _jsonOptions) ?? [];
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                "Файл із заявками пошкоджений або має неправильний формат JSON.",
                exception);
        }
    }

    // Спочатку записуємо тимчасовий файл, а потім замінюємо основний.
    public void Save(IReadOnlyCollection<Ticket> tickets)
    {
        ArgumentNullException.ThrowIfNull(tickets);

        string? directory = Path.GetDirectoryName(_filePath);

        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string temporaryFilePath = _filePath + ".tmp";
        string json = JsonSerializer.Serialize(tickets, _jsonOptions);

        try
        {
            File.WriteAllText(temporaryFilePath, json);
            File.Move(temporaryFilePath, _filePath, overwrite: true);
        }
        finally
        {
            // Прибираємо тимчасовий файл, якщо запис або заміна завершилися помилкою.
            if (File.Exists(temporaryFilePath))
            {
                File.Delete(temporaryFilePath);
            }
        }
    }
}
