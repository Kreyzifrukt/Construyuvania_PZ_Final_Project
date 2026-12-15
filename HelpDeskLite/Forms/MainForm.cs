using HelpDeskLite.Models;
using HelpDeskLite.Services;

namespace HelpDeskLite.Forms;

// Головне вікно для перегляду та обробки заявок.
public sealed class MainForm : Form
{
    private readonly TicketService _ticketService;
    private readonly DataGridView _ticketsGrid = new();
    private readonly TextBox _searchTextBox = new();
    private readonly ComboBox _statusFilterComboBox = new();
    private readonly ComboBox _sortComboBox = new();
    private readonly TextBox _detailsTextBox = new();
    private readonly Label _summaryLabel = new();

    private readonly Button _editButton = CreateButton("Редагувати");
    private readonly Button _deleteButton = CreateButton("Видалити");
    private readonly Button _statusButton = CreateButton("Змінити статус");
    private readonly Button _detailsButton = CreateButton("Історія / коментарі");
    private readonly Button _themeButton = CreateButton("Темна тема");

    public MainForm(TicketService ticketService)
    {
        ArgumentNullException.ThrowIfNull(ticketService);
        _ticketService = ticketService;

        Text = "HelpDesk Lite — система технічної підтримки";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 620);
        Size = new Size(1280, 760);

        BuildInterface();
        ThemeManager.Apply(this);
        UpdateThemeButtonText();
        RefreshTickets();
    }

    // Створює панель дій, фільтри, таблицю та панель подробиць.
    private void BuildInterface()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(8, 7, 8, 4),
            WrapContents = false,
            AutoScroll = true
        };

        Button addButton = CreateButton("Створити заявку");
        Button exportButton = CreateButton("Експорт CSV");
        Button backupButton = CreateButton("Резервна копія JSON");
        Button analyticsButton = CreateButton("Аналітика");

        toolbar.Controls.AddRange(
        [
            addButton, _editButton, _deleteButton, _statusButton,
            _detailsButton, exportButton, backupButton, analyticsButton, _themeButton
        ]);

        addButton.Click += (_, _) => AddTicket();
        _editButton.Click += (_, _) => EditSelectedTicket();
        _deleteButton.Click += (_, _) => DeleteSelectedTicket();
        _statusButton.Click += (_, _) => ChangeSelectedTicketStatus();
        _detailsButton.Click += (_, _) => ShowTicketDetails();
        exportButton.Click += (_, _) => ExportTickets();
        backupButton.Click += (_, _) => CreateJsonBackup();
        analyticsButton.Click += (_, _) => ShowAnalytics();
        _themeButton.Click += (_, _) => ToggleTheme();

        var filtersPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(10, 7, 8, 4),
            WrapContents = false,
            AutoScroll = true
        };

        filtersPanel.Controls.Add(CreateLabel("Пошук:"));
        _searchTextBox.Width = 220;
        _searchTextBox.PlaceholderText = "Тема або ім'я заявника";
        _searchTextBox.TextChanged += (_, _) => RefreshTickets();
        filtersPanel.Controls.Add(_searchTextBox);

        filtersPanel.Controls.Add(CreateLabel("Статус:", 18));
        _statusFilterComboBox.Width = 145;
        _statusFilterComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _statusFilterComboBox.Items.AddRange(["Усі статуси", "Нова", "У роботі", "Вирішена"]);
        _statusFilterComboBox.SelectedIndex = 0;
        _statusFilterComboBox.SelectedIndexChanged += (_, _) => RefreshTickets();
        filtersPanel.Controls.Add(_statusFilterComboBox);

        filtersPanel.Controls.Add(CreateLabel("Сортування:", 18));
        _sortComboBox.Width = 190;
        _sortComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _sortComboBox.Items.AddRange(
        [
            "Найновіші спочатку",
            "Найстаріші спочатку",
            "Пріоритет: високий → низький",
            "Пріоритет: низький → високий",
            "Дедлайн: найближчий"
        ]);
        _sortComboBox.SelectedIndex = 0;
        _sortComboBox.SelectedIndexChanged += (_, _) => RefreshTickets();
        filtersPanel.Controls.Add(_sortComboBox);
        filtersPanel.Controls.Add(CreatePriorityLegendItem(TicketPriority.Low, "Низький"));
        filtersPanel.Controls.Add(CreatePriorityLegendItem(TicketPriority.Medium, "Середній"));
        filtersPanel.Controls.Add(CreatePriorityLegendItem(TicketPriority.High, "Високий"));

        ConfigureGrid();

        _detailsTextBox.Dock = DockStyle.Fill;
        _detailsTextBox.Multiline = true;
        _detailsTextBox.ReadOnly = true;
        _detailsTextBox.ScrollBars = ScrollBars.Vertical;
        _detailsTextBox.BackColor = SystemColors.Window;
        _detailsTextBox.Font = new Font("Segoe UI", 9);

        var detailsPanel = new Panel
        {
            Dock = DockStyle.Right,
            Width = 280,
            Padding = new Padding(10)
        };
        var detailsLabel = new Label
        {
            Text = "Подробиці заявки",
            Dock = DockStyle.Top,
            Height = 28,
            Font = new Font(Font, FontStyle.Bold)
        };
        detailsPanel.Controls.Add(_detailsTextBox);
        detailsPanel.Controls.Add(detailsLabel);

        var contentPanel = new Panel { Dock = DockStyle.Fill };
        contentPanel.Controls.Add(_ticketsGrid);
        contentPanel.Controls.Add(detailsPanel);

        var summaryPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            Padding = new Padding(10, 5, 10, 4)
        };
        _summaryLabel.Dock = DockStyle.Fill;
        _summaryLabel.TextAlign = ContentAlignment.MiddleLeft;
        summaryPanel.Controls.Add(_summaryLabel);

        Controls.Add(contentPanel);
        Controls.Add(summaryPanel);
        Controls.Add(filtersPanel);
        Controls.Add(toolbar);
    }

    // Налаштовує таблицю та додає колонки заявки.
    private void ConfigureGrid()
    {
        _ticketsGrid.Dock = DockStyle.Fill;
        _ticketsGrid.ReadOnly = true;
        _ticketsGrid.AllowUserToAddRows = false;
        _ticketsGrid.AllowUserToDeleteRows = false;
        _ticketsGrid.AllowUserToResizeRows = false;
        _ticketsGrid.MultiSelect = false;
        _ticketsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _ticketsGrid.AutoGenerateColumns = false;
        _ticketsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _ticketsGrid.RowHeadersVisible = false;
        _ticketsGrid.BackgroundColor = SystemColors.Window;
        _ticketsGrid.SelectionChanged += (_, _) =>
        {
            UpdateActionButtons();
            RefreshDetailsPanel();
        };
        _ticketsGrid.CellFormatting += ApplyCellFormatting;
        _ticketsGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                EditSelectedTicket();
            }
        };

        AddGridColumn("Title", "Тема", 2.0f);
        AddGridColumn("Requester", "Заявник", 1.2f);
        AddGridColumn("Category", "Категорія", 1.2f);
        AddGridColumn("Priority", "Пріоритет", 0.8f);
        AddGridColumn("Status", "Статус", 0.8f);
        AddGridColumn("CreatedAt", "Створено", 1.1f);
        AddGridColumn("Deadline", "Термін", 1.0f);
    }

    // Додає колонку таблиці та задає її ширину.
    private void AddGridColumn(string propertyName, string headerText, float fillWeight)
    {
        _ticketsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = propertyName,
            HeaderText = headerText,
            FillWeight = fillWeight,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });
    }

    private static Button CreateButton(string text)
    {
        return new Button
        {
            Text = text,
            AutoSize = true,
            Height = 30,
            Margin = new Padding(3)
        };
    }

    private static Label CreateLabel(string text, int leftMargin = 0)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Margin = new Padding(leftMargin, 7, 6, 0)
        };
    }

    // Створює кольоровий елемент легенди для одного з пріоритетів.
    private static Label CreatePriorityLegendItem(TicketPriority priority, string text)
    {
        return new Label
        {
            Text = text,
            Tag = priority,
            AutoSize = true,
            Padding = new Padding(5, 3, 5, 3),
            Margin = new Padding(5, 1, 2, 0)
        };
    }

    // Перемикає тему, оновлює всі елементи й зберігає вибір користувача.
    private void ToggleTheme()
    {
        ThemeManager.Toggle();
        ThemeManager.Apply(this);
        UpdateThemeButtonText();
        _ticketsGrid.Invalidate();
    }

    // Показує назву теми, на яку перемкнеться програма після натискання.
    private void UpdateThemeButtonText()
    {
        _themeButton.Text = ThemeManager.IsDark ? "Світла тема" : "Темна тема";
    }

    // Залишає кольори пріоритетів видимими навіть для вибраного рядка.
    private void ApplyCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 ||
            _ticketsGrid.Rows[e.RowIndex].DataBoundItem is not TicketRow ticketRow)
        {
            return;
        }

        if (_ticketsGrid.Columns[e.ColumnIndex].DataPropertyName == "Priority")
        {
            (Color background, Color foreground) =
                ThemeManager.GetPriorityColors(ticketRow.PriorityLevel);

            e.CellStyle.BackColor = background;
            e.CellStyle.ForeColor = foreground;
            e.CellStyle.SelectionBackColor = background;
            e.CellStyle.SelectionForeColor = foreground;
            e.FormattingApplied = true;
            return;
        }

        if (ticketRow.IsOverdue)
        {
            e.CellStyle.BackColor = ThemeManager.Palette.OverdueBackground;
            e.CellStyle.ForeColor = ThemeManager.Palette.OverdueText;
            e.CellStyle.SelectionBackColor = ThemeManager.Palette.OverdueBackground;
            e.CellStyle.SelectionForeColor = ThemeManager.Palette.OverdueText;
            e.FormattingApplied = true;
        }
    }

    // Додає нову заявку після підтвердження форми.
    private void AddTicket()
    {
        using var form = new TicketForm();
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            ExecuteSafely(() => _ticketService.Add(form.Ticket));
        }
    }

    // Відкриває форму редагування вибраної заявки.
    private void EditSelectedTicket()
    {
        Ticket? selectedTicket = GetSelectedTicket();
        if (selectedTicket is null) return;

        using var form = new TicketForm(selectedTicket);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            ExecuteSafely(() => _ticketService.Update(form.Ticket));
        }
    }

    // Видаляє заявку лише після підтвердження користувача.
    private void DeleteSelectedTicket()
    {
        Ticket? selectedTicket = GetSelectedTicket();
        if (selectedTicket is null) return;

        DialogResult answer = MessageBox.Show(
            $"Видалити заявку «{selectedTicket.Title}»?",
            "Підтвердження видалення",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (answer == DialogResult.Yes)
        {
            ExecuteSafely(() => _ticketService.Delete(selectedTicket.Id));
        }
    }

    // Переводить заявку до наступного логічного статусу.
    private void ChangeSelectedTicketStatus()
    {
        Ticket? selectedTicket = GetSelectedTicket();
        if (selectedTicket is null) return;

        TicketStatus nextStatus = selectedTicket.Status switch
        {
            TicketStatus.New => TicketStatus.InProgress,
            TicketStatus.InProgress => TicketStatus.Resolved,
            TicketStatus.Resolved => TicketStatus.InProgress,
            _ => selectedTicket.Status
        };

        ExecuteSafely(() => _ticketService.ChangeStatus(selectedTicket.Id, nextStatus));
    }

    // Відкриває вікно історії змін і коментарів.
    private void ShowTicketDetails()
    {
        Ticket? selectedTicket = GetSelectedTicket();
        if (selectedTicket is null) return;

        using var form = new TicketDetailsForm(_ticketService, selectedTicket.Id);
        form.ShowDialog(this);
        RefreshTickets();
    }

    // Експортує повний список заявок у CSV.
    private void ExportTickets()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Експорт заявок",
            Filter = "CSV-файли (*.csv)|*.csv",
            DefaultExt = "csv",
            AddExtension = true,
            FileName = $"helpdesk-tickets-{DateTime.Now:yyyyMMdd}.csv",
            OverwritePrompt = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            TicketCsvExporter.Export(_ticketService.GetAll(), dialog.FileName);
            MessageBox.Show("Заявки успішно експортовано.", "Експорт завершено",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            ShowError(exception, "Не вдалося експортувати заявки");
        }
    }

    // Створює JSON-копію заявок, історії та коментарів.
    private void CreateJsonBackup()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Створення резервної копії",
            Filter = "JSON-файли (*.json)|*.json",
            DefaultExt = "json",
            AddExtension = true,
            FileName = $"helpdesk-backup-{DateTime.Now:yyyyMMdd-HHmm}.json",
            OverwritePrompt = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            new HelpDeskLite.Storage.JsonTicketRepository(dialog.FileName).Save(_ticketService.GetAll());
            MessageBox.Show("Резервну копію успішно створено.", "Резервне копіювання",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            ShowError(exception, "Не вдалося створити резервну копію");
        }
    }

    // Відкриває статистику за поточними заявками.
    private void ShowAnalytics()
    {
        using var form = new AnalyticsForm(_ticketService.GetStatistics(), _ticketService.GetAll());
        form.ShowDialog(this);
    }

    // Повертає вибрану в таблиці заявку.
    private Ticket? GetSelectedTicket()
    {
        if (_ticketsGrid.CurrentRow?.DataBoundItem is not TicketRow selectedRow)
        {
            return null;
        }

        return _ticketService.GetById(selectedRow.Id);
    }

    // Оновлює список із пошуком, фільтрацією та вибраним сортуванням.
    private void RefreshTickets()
    {
        TicketStatus? selectedStatus = _statusFilterComboBox.SelectedIndex switch
        {
            1 => TicketStatus.New,
            2 => TicketStatus.InProgress,
            3 => TicketStatus.Resolved,
            _ => null
        };

        IEnumerable<Ticket> query = _ticketService.GetAll(_searchTextBox.Text, selectedStatus);
        query = _sortComboBox.SelectedIndex switch
        {
            1 => query.OrderBy(ticket => ticket.CreatedAt),
            2 => query.OrderByDescending(ticket => ticket.Priority).ThenByDescending(ticket => ticket.CreatedAt),
            3 => query.OrderBy(ticket => ticket.Priority).ThenByDescending(ticket => ticket.CreatedAt),
            4 => query.OrderBy(ticket => ticket.Deadline ?? DateTime.MaxValue),
            _ => query.OrderByDescending(ticket => ticket.CreatedAt)
        };

        List<TicketRow> rows = query.Select(ticket => new TicketRow
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Requester = ticket.RequesterName,
            Category = GetCategoryLabel(ticket.Category),
            Priority = GetPriorityLabel(ticket.Priority),
            Status = GetStatusLabel(ticket.Status),
            CreatedAt = ticket.CreatedAt.ToString("dd.MM.yyyy HH:mm"),
            Deadline = ticket.Deadline?.ToString("dd.MM.yyyy") ?? "—",
            PriorityLevel = ticket.Priority,
            IsOverdue = ticket.Status != TicketStatus.Resolved &&
                ticket.Deadline.HasValue && ticket.Deadline.Value.Date < DateTime.Today
        }).ToList();

        _ticketsGrid.DataSource = rows;

        // Кольори застосовуються до окремих комірок подією CellFormatting.
        // Тому вони не зникають під час вибору рядка або перемикання теми.
        _ticketsGrid.Invalidate();

        TicketStatistics statistics = _ticketService.GetStatistics();
        _summaryLabel.Text =
            $"Усього: {statistics.TotalTickets} | Відкриті: {statistics.OpenTickets} | " +
            $"Вирішені: {statistics.ResolvedTickets} | Прострочені: {statistics.OverdueTickets}";

        UpdateActionButtons();
        RefreshDetailsPanel();
    }

    // Показує інформацію про вибрану заявку в бічній панелі.
    private void RefreshDetailsPanel()
    {
        Ticket? ticket = GetSelectedTicket();
        if (ticket is null)
        {
            _detailsTextBox.Text = "Виберіть заявку, щоб переглянути її подробиці.";
            return;
        }

        _detailsTextBox.Text =
            $"Тема: {ticket.Title}{Environment.NewLine}" +
            $"Заявник: {ticket.RequesterName}{Environment.NewLine}" +
            $"Категорія: {GetCategoryLabel(ticket.Category)}{Environment.NewLine}" +
            $"Пріоритет: {GetPriorityLabel(ticket.Priority)}{Environment.NewLine}" +
            $"Статус: {GetStatusLabel(ticket.Status)}{Environment.NewLine}" +
            $"Створено: {ticket.CreatedAt:dd.MM.yyyy HH:mm}{Environment.NewLine}" +
            $"Оновлено: {ticket.UpdatedAt?.ToString("dd.MM.yyyy HH:mm") ?? "—"}{Environment.NewLine}" +
            $"Дедлайн: {ticket.Deadline?.ToString("dd.MM.yyyy") ?? "—"}{Environment.NewLine}" +
            $"Коментарів: {ticket.Comments.Count}{Environment.NewLine}{Environment.NewLine}" +
            $"Опис:{Environment.NewLine}{ticket.Description}";
    }

    // Вмикає кнопки дій лише тоді, коли вибрана заявка.
    private void UpdateActionButtons()
    {
        Ticket? selectedTicket = GetSelectedTicket();
        _editButton.Enabled = selectedTicket is not null;
        _deleteButton.Enabled = selectedTicket is not null;
        _statusButton.Enabled = selectedTicket is not null;
        _detailsButton.Enabled = selectedTicket is not null;

        _statusButton.Text = selectedTicket?.Status switch
        {
            TicketStatus.New => "Взяти в роботу",
            TicketStatus.InProgress => "Позначити як вирішену",
            TicketStatus.Resolved => "Повернути в роботу",
            _ => "Змінити статус"
        };
    }

    private void ExecuteSafely(Action action)
    {
        try
        {
            action();
            RefreshTickets();
        }
        catch (Exception exception)
        {
            ShowError(exception, "Не вдалося виконати операцію");
        }
    }

    private void ShowError(Exception exception, string title)
    {
        MessageBox.Show(exception.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private static string GetCategoryLabel(TicketCategory category) => category switch
    {
        TicketCategory.Software => "Програмне забезпечення",
        TicketCategory.Hardware => "Обладнання",
        TicketCategory.Network => "Мережа",
        _ => "Інше"
    };

    private static string GetPriorityLabel(TicketPriority priority) => priority switch
    {
        TicketPriority.Low => "Низький",
        TicketPriority.Medium => "Середній",
        TicketPriority.High => "Високий",
        _ => "Невідомий"
    };

    private static string GetStatusLabel(TicketStatus status) => status switch
    {
        TicketStatus.New => "Нова",
        TicketStatus.InProgress => "У роботі",
        TicketStatus.Resolved => "Вирішена",
        _ => "Невідомий"
    };

    // Модель рядка таблиці з підготовленими для показу значеннями.
    private sealed class TicketRow
    {
        public Guid Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Requester { get; init; } = string.Empty;
        public string Category { get; init; } = string.Empty;
        public string Priority { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
        public string CreatedAt { get; init; } = string.Empty;
        public string Deadline { get; init; } = string.Empty;
        public TicketPriority PriorityLevel { get; init; }
        public bool IsOverdue { get; init; }
    }
}
