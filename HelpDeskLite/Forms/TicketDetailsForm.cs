using HelpDeskLite.Models;
using HelpDeskLite.Services;

namespace HelpDeskLite.Forms;

// Вікно перегляду історії та коментарів до вибраної заявки.
public sealed class TicketDetailsForm : Form
{
    private readonly TicketService _ticketService;
    private readonly Guid _ticketId;

    private readonly ListBox _historyListBox = new();
    private readonly ListBox _commentsListBox = new();
    private readonly TextBox _commentTextBox = new();

    public TicketDetailsForm(TicketService ticketService, Guid ticketId)
    {
        ArgumentNullException.ThrowIfNull(ticketService);

        _ticketService = ticketService;
        _ticketId = ticketId;

        Text = "Історія та коментарі заявки";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(720, 480);
        Size = new Size(820, 560);

        BuildInterface();
        RefreshDetails();
        ThemeManager.Apply(this);
    }

    // Створює вкладки історії та коментарів.
    private void BuildInterface()
    {
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Padding = new Point(12, 5)
        };

        var historyTab = new TabPage("Історія змін");
        _historyListBox.Dock = DockStyle.Fill;
        _historyListBox.HorizontalScrollbar = true;
        historyTab.Controls.Add(_historyListBox);

        var commentsTab = new TabPage("Коментарі");
        var commentsLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(8),
            ColumnCount = 1,
            RowCount = 3
        };
        commentsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        commentsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        commentsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        _commentsListBox.Dock = DockStyle.Fill;
        _commentsListBox.HorizontalScrollbar = true;

        _commentTextBox.Dock = DockStyle.Fill;
        _commentTextBox.Multiline = true;
        _commentTextBox.MaxLength = 1000;
        _commentTextBox.ScrollBars = ScrollBars.Vertical;
        _commentTextBox.PlaceholderText = "Введіть коментар до заявки...";

        var addCommentButton = new Button
        {
            Text = "Додати коментар",
            AutoSize = true,
            Anchor = AnchorStyles.Right
        };
        addCommentButton.Click += (_, _) => AddComment();

        commentsLayout.Controls.Add(_commentsListBox, 0, 0);
        commentsLayout.Controls.Add(_commentTextBox, 0, 1);
        commentsLayout.Controls.Add(addCommentButton, 0, 2);
        commentsTab.Controls.Add(commentsLayout);

        tabs.TabPages.Add(historyTab);
        tabs.TabPages.Add(commentsTab);
        Controls.Add(tabs);
    }

    // Завантажує найновіші записи з сервісу.
    private void RefreshDetails()
    {
        Ticket? ticket = _ticketService.GetById(_ticketId);

        if (ticket is null)
        {
            MessageBox.Show(
                "Заявку не знайдено.",
                "Інформація недоступна",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            Close();
            return;
        }

        Text = $"Історія та коментарі — {ticket.Title}";

        _historyListBox.Items.Clear();

        foreach (TicketHistoryEntry entry in ticket.History.OrderBy(item => item.ChangedAt))
        {
            _historyListBox.Items.Add(
                $"{entry.ChangedAt:dd.MM.yyyy HH:mm:ss} | {entry.ChangedBy} | {entry.Action}: {entry.Details}");
        }

        _commentsListBox.Items.Clear();

        foreach (TicketComment comment in ticket.Comments.OrderBy(item => item.CreatedAt))
        {
            _commentsListBox.Items.Add(
                $"{comment.CreatedAt:dd.MM.yyyy HH:mm:ss} | {comment.Author}: {comment.Text}");
        }
    }

    // Перевіряє та зберігає новий коментар.
    private void AddComment()
    {
        try
        {
            _ticketService.AddComment(_ticketId, _commentTextBox.Text);
            _commentTextBox.Clear();
            RefreshDetails();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                exception.Message,
                "Не вдалося додати коментар",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }
}
