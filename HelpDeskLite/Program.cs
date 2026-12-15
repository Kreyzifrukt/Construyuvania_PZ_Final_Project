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

        // Зберігаємо файл із заявками в профілі поточного користувача.
        string appDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HelpDeskLite");

        string dataFilePath = Path.Combine(appDataFolder, "tickets.json");

        try
        {
            ITicketRepository repository = new JsonTicketRepository(dataFilePath);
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
