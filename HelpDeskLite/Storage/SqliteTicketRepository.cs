using Microsoft.Data.Sqlite;
using HelpDeskLite.Models;

namespace HelpDeskLite.Storage;

// Зберігає заявки, історію та коментарі в локальній базі SQLite.
public sealed class SqliteTicketRepository : ITicketRepository
{
    private readonly string _connectionString;

    public SqliteTicketRepository(string databasePath, string? legacyJsonPath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        string? directory = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true,
            Pooling = false
        }.ToString();

        InitializeDatabase();

        // Одноразово переносимо заявки зі старого JSON-файлу після оновлення програми.
        if (!string.IsNullOrWhiteSpace(legacyJsonPath) &&
            File.Exists(legacyJsonPath) &&
            Load().Count == 0)
        {
            List<Ticket> oldTickets = new JsonTicketRepository(legacyJsonPath).Load();
            if (oldTickets.Count > 0)
            {
                Save(oldTickets);
            }
        }
    }

    // Створює таблиці під час першого запуску програми.
    private void InitializeDatabase()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Tickets (
                Id TEXT PRIMARY KEY,
                RequesterName TEXT NOT NULL,
                Title TEXT NOT NULL,
                Description TEXT NOT NULL,
                Category INTEGER NOT NULL,
                Priority INTEGER NOT NULL,
                Status INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NULL,
                Deadline TEXT NULL
            );

            CREATE TABLE IF NOT EXISTS TicketHistory (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TicketId TEXT NOT NULL,
                ChangedAt TEXT NOT NULL,
                ChangedBy TEXT NOT NULL,
                Action TEXT NOT NULL,
                Details TEXT NOT NULL,
                PreviousStatus INTEGER NULL,
                NewStatus INTEGER NULL,
                FOREIGN KEY (TicketId) REFERENCES Tickets(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS TicketComments (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TicketId TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                Author TEXT NOT NULL,
                Text TEXT NOT NULL,
                FOREIGN KEY (TicketId) REFERENCES Tickets(Id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS IX_TicketHistory_TicketId ON TicketHistory(TicketId);
            CREATE INDEX IF NOT EXISTS IX_TicketComments_TicketId ON TicketComments(TicketId);
            """;
        command.ExecuteNonQuery();
    }

    // Завантажує заявки та пов'язані з ними записи історії й коментарі.
    public List<Ticket> Load()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var tickets = new List<Ticket>();
        var ticketsById = new Dictionary<string, Ticket>();

        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT Id, RequesterName, Title, Description, Category, Priority, Status,
                       CreatedAt, UpdatedAt, Deadline
                FROM Tickets
                ORDER BY CreatedAt DESC;
                """;

            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                var ticket = new Ticket
                {
                    Id = Guid.Parse(reader.GetString(0)),
                    RequesterName = reader.GetString(1),
                    Title = reader.GetString(2),
                    Description = reader.GetString(3),
                    Category = (TicketCategory)reader.GetInt32(4),
                    Priority = (TicketPriority)reader.GetInt32(5),
                    Status = (TicketStatus)reader.GetInt32(6),
                    CreatedAt = ParseDate(reader.GetString(7)),
                    UpdatedAt = reader.IsDBNull(8) ? null : ParseDate(reader.GetString(8)),
                    Deadline = reader.IsDBNull(9) ? null : ParseDate(reader.GetString(9))
                };

                tickets.Add(ticket);
                ticketsById[ticket.Id.ToString()] = ticket;
            }
        }

        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT TicketId, ChangedAt, ChangedBy, Action, Details, PreviousStatus, NewStatus
                FROM TicketHistory
                ORDER BY ChangedAt;
                """;

            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (!ticketsById.TryGetValue(reader.GetString(0), out Ticket? ticket))
                {
                    continue;
                }

                ticket.History.Add(new TicketHistoryEntry
                {
                    ChangedAt = ParseDate(reader.GetString(1)),
                    ChangedBy = reader.GetString(2),
                    Action = reader.GetString(3),
                    Details = reader.GetString(4),
                    PreviousStatus = reader.IsDBNull(5) ? null : (TicketStatus)reader.GetInt32(5),
                    NewStatus = reader.IsDBNull(6) ? null : (TicketStatus)reader.GetInt32(6)
                });
            }
        }

        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT TicketId, CreatedAt, Author, Text
                FROM TicketComments
                ORDER BY CreatedAt;
                """;

            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (!ticketsById.TryGetValue(reader.GetString(0), out Ticket? ticket))
                {
                    continue;
                }

                ticket.Comments.Add(new TicketComment
                {
                    CreatedAt = ParseDate(reader.GetString(1)),
                    Author = reader.GetString(2),
                    Text = reader.GetString(3)
                });
            }
        }

        return tickets;
    }

    // Записує весь актуальний набір даних в одній транзакції.
    public void Save(IReadOnlyCollection<Ticket> tickets)
    {
        ArgumentNullException.ThrowIfNull(tickets);

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();

        using (var deleteCommand = connection.CreateCommand())
        {
            deleteCommand.Transaction = transaction;
            deleteCommand.CommandText = "DELETE FROM Tickets;";
            deleteCommand.ExecuteNonQuery();
        }

        foreach (Ticket ticket in tickets)
        {
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = """
                    INSERT INTO Tickets
                    (Id, RequesterName, Title, Description, Category, Priority, Status, CreatedAt, UpdatedAt, Deadline)
                    VALUES
                    ($id, $requester, $title, $description, $category, $priority, $status, $created, $updated, $deadline);
                    """;
                command.Parameters.AddWithValue("$id", ticket.Id.ToString());
                command.Parameters.AddWithValue("$requester", ticket.RequesterName);
                command.Parameters.AddWithValue("$title", ticket.Title);
                command.Parameters.AddWithValue("$description", ticket.Description);
                command.Parameters.AddWithValue("$category", (int)ticket.Category);
                command.Parameters.AddWithValue("$priority", (int)ticket.Priority);
                command.Parameters.AddWithValue("$status", (int)ticket.Status);
                command.Parameters.AddWithValue("$created", FormatDate(ticket.CreatedAt));
                command.Parameters.AddWithValue("$updated", ticket.UpdatedAt.HasValue ? FormatDate(ticket.UpdatedAt.Value) : DBNull.Value);
                command.Parameters.AddWithValue("$deadline", ticket.Deadline.HasValue ? FormatDate(ticket.Deadline.Value) : DBNull.Value);
                command.ExecuteNonQuery();
            }

            foreach (TicketHistoryEntry entry in ticket.History)
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = """
                    INSERT INTO TicketHistory
                    (TicketId, ChangedAt, ChangedBy, Action, Details, PreviousStatus, NewStatus)
                    VALUES ($ticketId, $changedAt, $changedBy, $action, $details, $previousStatus, $newStatus);
                    """;
                command.Parameters.AddWithValue("$ticketId", ticket.Id.ToString());
                command.Parameters.AddWithValue("$changedAt", FormatDate(entry.ChangedAt));
                command.Parameters.AddWithValue("$changedBy", entry.ChangedBy);
                command.Parameters.AddWithValue("$action", entry.Action);
                command.Parameters.AddWithValue("$details", entry.Details);
                command.Parameters.AddWithValue("$previousStatus", entry.PreviousStatus.HasValue ? (object)(int)entry.PreviousStatus.Value : DBNull.Value);
                command.Parameters.AddWithValue("$newStatus", entry.NewStatus.HasValue ? (object)(int)entry.NewStatus.Value : DBNull.Value);
                command.ExecuteNonQuery();
            }

            foreach (TicketComment comment in ticket.Comments)
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = """
                    INSERT INTO TicketComments (TicketId, CreatedAt, Author, Text)
                    VALUES ($ticketId, $createdAt, $author, $text);
                    """;
                command.Parameters.AddWithValue("$ticketId", ticket.Id.ToString());
                command.Parameters.AddWithValue("$createdAt", FormatDate(comment.CreatedAt));
                command.Parameters.AddWithValue("$author", comment.Author);
                command.Parameters.AddWithValue("$text", comment.Text);
                command.ExecuteNonQuery();
            }
        }

        transaction.Commit();
    }

    private static string FormatDate(DateTime value) => value.ToString("O");

    private static DateTime ParseDate(string value) => DateTime.Parse(
        value,
        System.Globalization.CultureInfo.InvariantCulture,
        System.Globalization.DateTimeStyles.RoundtripKind);
}
