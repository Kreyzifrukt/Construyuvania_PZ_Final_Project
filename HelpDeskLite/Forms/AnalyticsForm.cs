using HelpDeskLite.Models;

namespace HelpDeskLite.Forms;

// Показує коротку статистику та діаграми за заявками.
public sealed class AnalyticsForm : Form
{
    private readonly TicketStatistics _statistics;
    private readonly List<Ticket> _tickets;

    public AnalyticsForm(TicketStatistics statistics, IEnumerable<Ticket> tickets)
    {
        _statistics = statistics;
        _tickets = tickets.ToList();

        Text = "Аналітика HelpDesk Lite";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(720, 520);
        Size = new Size(820, 600);

        BuildInterface();
        ThemeManager.Apply(this);
    }

    // Створює підсумкові показники та область малювання діаграм.
    private void BuildInterface()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 1,
            RowCount = 2
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var summary = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font(Font, FontStyle.Bold),
            Text = $"Усього заявок: {_statistics.TotalTickets}    Відкриті: {_statistics.OpenTickets}    " +
                   $"Вирішені: {_statistics.ResolvedTickets}    Прострочені: {_statistics.OverdueTickets}"
        };

        var chart = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = SystemColors.Window
        };
        chart.Paint += DrawCharts;

        layout.Controls.Add(summary, 0, 0);
        layout.Controls.Add(chart, 0, 1);
        Controls.Add(layout);
    }

    // Малює стовпчикові діаграми за статусами та пріоритетами.
    private void DrawCharts(object? sender, PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        DrawBarChart(graphics, "Заявки за статусом",
            [
                ("Нові", _tickets.Count(ticket => ticket.Status == TicketStatus.New), Color.SteelBlue),
                ("У роботі", _tickets.Count(ticket => ticket.Status == TicketStatus.InProgress), Color.DarkOrange),
                ("Вирішені", _statistics.ResolvedTickets, Color.SeaGreen)
            ],
            25, 35, Math.Max(250, (sender as Control)?.Width / 2 - 45 ?? 300));

        DrawBarChart(graphics, "Заявки за пріоритетом",
            [
                ("Низький", _statistics.LowPriorityTickets, Color.SeaGreen),
                ("Середній", _statistics.MediumPriorityTickets, Color.Goldenrod),
                ("Високий", _statistics.HighPriorityTickets, Color.IndianRed)
            ],
            Math.Max(330, (sender as Control)?.Width / 2 + 10 ?? 350), 35,
            Math.Max(250, (sender as Control)?.Width / 2 - 45 ?? 300));
    }

    // Малює окрему діаграму з підписами та пропорційними стовпчиками.
    private static void DrawBarChart(
        Graphics graphics,
        string title,
        (string Label, int Value, Color Color)[] values,
        int x,
        int y,
        int width)
    {
        using var titleFont = new Font("Segoe UI", 11, FontStyle.Bold);
        using var labelFont = new Font("Segoe UI", 9);
        using var textBrush = new SolidBrush(ThemeManager.Palette.Text);

        graphics.DrawString(title, titleFont, textBrush, x, y);
        int maxValue = Math.Max(1, values.Max(item => item.Value));
        int barY = y + 48;

        foreach (var item in values)
        {
            graphics.DrawString($"{item.Label} ({item.Value})", labelFont, textBrush, x, barY);
            int barWidth = (int)((width - 12) * (item.Value / (double)maxValue));

            using var barBrush = new SolidBrush(item.Color);
            graphics.FillRectangle(barBrush, x, barY + 22, Math.Max(2, barWidth), 20);
            barY += 76;
        }
    }
}
