using HelpDeskLite.Forms;
using HelpDeskLite.Services;
using HelpDeskLite.Storage;

namespace HelpDeskLite;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        string appDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HelpDeskLite");

        ThemeManager.Initialize(Path.Combine(appDataFolder, "settings.json"));

        string databasePath = Path.Combine(appDataFolder, "helpdesk.db");
        string legacyJsonPath = Path.Combine(appDataFolder, "tickets.json");

        try
        {
            // Під час першого запуску нова база автоматично отримає дані зі старого JSON.
            ITicketRepository repository = new SqliteTicketRepository(databasePath, legacyJsonPath);
            var ticketService = new TicketService(repository);

            Application.Run(new MainForm(ticketService));
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Не вдалося запустити програму. Деталі: {exception.Message}",
                "Помилка запуску",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
