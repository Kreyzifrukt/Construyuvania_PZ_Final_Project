using HelpDeskLite.Models;

namespace HelpDeskLite.Storage;

// Контракт для завантаження та збереження заявок.
public interface ITaskRepository
{
    List<Ticket> Load();

    void Save(IReadOnlyCollection<Ticket> tickets);
}
