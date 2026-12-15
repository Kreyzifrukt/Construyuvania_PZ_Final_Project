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

    private readonly Button _editButton = new()
    {
        AutoSize = true,
        Height = 30,
        Margin = new Padding(3)
    };

    private readonly Button _deleteButton = new()
    {
        AutoSize = true,
        Height = 30,
        Margin = new Padding(3)
    };

    private readonly Button _statusButton = new()
    {
        AutoSize = true,
        Height = 30,
        Margin = new Padding(3)
    };

    private readonly Button _detailsButton = new()
    {
        AutoSize = true,
        Height = 30,
        Margin = new Padding(3)
    };

    private readonly Label _summaryLabel = new();

    public MainForm(TicketService ticketService)
    {
        ArgumentNullException.ThrowIfNull(ticketService);

        _ticketService = ticketService;

        Text = "HelpDesk Lite — система технічної підтримки";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 560);
        Size = new Size(1120, 700);

        BuildInterface();
        RefreshTickets();
    }

    // Створює головне вікно, панель керування, фільтри та таблицю заявок.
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

        var addButton = CreateButton("Створити заявку");
        _editButton.Text = "Редагувати";
        _deleteButton.Text = "Видалити";
        _statusButton.Text = "Змінити статус";
        _detailsButton.Text = "Історія / коментарі";

        var exportButton = CreateButton("Експорт CSV");

        toolbar.Controls.Add(addButton);
        toolbar.Controls.Add(_editButton);
        toolbar.Controls.Add(_deleteButton);
        toolbar.Controls.Add(_statusButton);
        toolbar.Controls.Add(_detailsButton);
        toolbar.Controls.Add(exportButton);

        addButton.Click += (_, _) => AddTicket();
        _editButton.Click += (_, _) => EditSelectedTicket();
        _deleteButton.Click += (_, _) => DeleteSelectedTicket();
        _statusButton.Click += (_, _) => ChangeSelectedTicketStatus();
        _detailsButton.Click += (_, _) => ShowTicketDetails();
        exportButton.Click += (_, _) => ExportTickets();

        var filtersPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(10, 7, 8, 4),
            WrapContents = false
        };

        var searchLabel = new Label
        {
            Text = "Пошук:",
            AutoSize = true,
            Margin = new Padding(0, 7, 6, 0)
        };

        _searchTextBox.Width = 260;
        _searchTextBox.PlaceholderText = "Тема або ім'я заявника";
        _searchTextBox.TextChanged += (_, _) => RefreshTickets();

        var statusLabel = new Label
        {
            Text = "Статус:",
            AutoSize = true,
            Margin = new Padding(18, 7, 6, 0)
        };

        _statusFilterComboBox.Width = 170;
        _statusFilterComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _statusFilterComboBox.Items.AddRange(new object[]
        {
            "Усі статуси",
            "Нова",
            "У роботі",
            "Вирішена"
        });

        if (_statusFilterComboBox.Items.Count > 0)
        {
            _statusFilterComboBox.SelectedIndex = 0;
        }

        _statusFilterComboBox.SelectedIndexChanged += (_, _) => RefreshTickets();

        filtersPanel.Controls.Add(searchLabel);
        filtersPanel.Controls.Add(_searchTextBox);
        filtersPanel.Controls.Add(statusLabel);
        filtersPanel.Controls.Add(_statusFilterComboBox);

        ConfigureGrid();

        var summaryPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            Padding = new Padding(10, 5, 10, 4)
        };

        _summaryLabel.Dock = DockStyle.Fill;
        _summaryLabel.TextAlign = ContentAlignment.MiddleLeft;
        summaryPanel.Controls.Add(_summaryLabel);

        Controls.Add(_ticketsGrid);
        Controls.Add(summaryPanel);
        Controls.Add(filtersPanel);
        Controls.Add(toolbar);
    }

    // Налаштовує таблицю для безпечного перегляду заявок без прямого редагування комірок.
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
        _ticketsGrid.SelectionChanged += (_, _) => UpdateActionButtons();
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

    // Додає колонку таблиці та задає її ширину відносно інших колонок.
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

    // Створює кнопку з однаковими базовими параметрами.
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

        if (selectedTicket is null)
        {
            return;
        }

        using var form = new TicketForm(selectedTicket);

        if (form.ShowDialog(this) == DialogResult.OK)
        {
            ExecuteSafely(() => _ticketService.Update(form.Ticket));
        }
    }

    // Видаляє вибрану заявку лише після підтвердження користувача.
    private void DeleteSelectedTicket()
    {
        Ticket? selectedTicket = GetSelectedTicket();

        if (selectedTicket is null)
        {
            return;
        }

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

        if (selectedTicket is null)
        {
            return;
        }

        TicketStatus nextStatus = selectedTicket.Status switch
        {
            TicketStatus.New => TicketStatus.InProgress,
            TicketStatus.InProgress => TicketStatus.Resolved,
            TicketStatus.Resolved => TicketStatus.InProgress,
            _ => selectedTicket.Status
        };

        ExecuteSafely(() => _ticketService.ChangeStatus(selectedTicket.Id, nextStatus));
    }

    // Відкриває окреме вікно з історією та коментарями заявки.
    private void ShowTicketDetails()
    {
        Ticket? selectedTicket = GetSelectedTicket();

        if (selectedTicket is null)
        {
            return;
        }

        using var form = new TicketDetailsForm(_ticketService, selectedTicket.Id);
        form.ShowDialog(this);
        RefreshTickets();
    }

    // Експортує всі заявки, а не лише рядки, що залишилися після фільтрації.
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

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            TicketCsvExporter.Export(_ticketService.GetAll(), dialog.FileName);

            MessageBox.Show(
                "Заявки успішно експортовано.",
                "Експорт завершено",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                exception.Message,
                "Не вдалося експортувати заявки",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    // Повертає заявку, вибрану в таблиці.
    private Ticket? GetSelectedTicket()
    {
        if (_ticketsGrid.CurrentRow?.DataBoundItem is not TicketRow selectedRow)
        {
            return null;
        }

        return _ticketService.GetById(selectedRow.Id);
    }

    // Оновлює таблицю відповідно до поточного пошукового запиту та фільтра.
    private void RefreshTickets()
    {
        TicketStatus? selectedStatus = _statusFilterComboBox.SelectedIndex switch
        {
            1 => TicketStatus.New,
            2 => TicketStatus.InProgress,
            3 => TicketStatus.Resolved,
            _ => null
        };

        List<TicketRow> rows = _ticketService
            .GetAll(_searchTextBox.Text, selectedStatus)
            .Select(ticket => new TicketRow
            {
                Id = ticket.Id,
                Title = ticket.Title,
                Requester = ticket.RequesterName,
                Category = GetCategoryLabel(ticket.Category),
                Priority = GetPriorityLabel(ticket.Priority),
                Status = GetStatusLabel(ticket.Status),
                CreatedAt = ticket.CreatedAt.ToString("dd.MM.yyyy HH:mm"),
                Deadline = ticket.Deadline?.ToString("dd.MM.yyyy") ?? "—",
                IsOverdue = ticket.Status != TicketStatus.Resolved &&
                    ticket.Deadline.HasValue &&
                    ticket.Deadline.Value.Date < DateTime.Today
            })
            .ToList();

        _ticketsGrid.DataSource = rows;

        foreach (DataGridViewRow row in _ticketsGrid.Rows)
        {
            if (row.DataBoundItem is TicketRow ticketRow && ticketRow.IsOverdue)
            {
                row.DefaultCellStyle.BackColor = Color.MistyRose;
                row.DefaultCellStyle.ForeColor = Color.DarkRed;
            }
        }

        TicketStatistics statistics = _ticketService.GetStatistics();

        _summaryLabel.Text =
            $"Усього: {statistics.TotalTickets} | Відкриті: {statistics.OpenTickets} | " +
            $"Вирішені: {statistics.ResolvedTickets} | Прострочені: {statistics.OverdueTickets}" +
            Environment.NewLine +
            $"Пріоритети: низький — {statistics.LowPriorityTickets}, " +
            $"середній — {statistics.MediumPriorityTickets}, високий — {statistics.HighPriorityTickets}";

        UpdateActionButtons();
    }

    // Вмикає кнопки лише тоді, коли в таблиці вибрана заявка.
    private void UpdateActionButtons()
    {
        Ticket? selectedTicket = GetSelectedTicket();

        _editButton.Enabled = selectedTicket is not null;
        _deleteButton.Enabled = selectedTicket is not null;
        _statusButton.Enabled = selectedTicket is not null;
        _detailsButton.Enabled = selectedTicket is not null;

        if (selectedTicket is null)
        {
            _statusButton.Text = "Змінити статус";
            return;
        }

        _statusButton.Text = selectedTicket.Status switch
        {
            TicketStatus.New => "Взяти в роботу",
            TicketStatus.InProgress => "Позначити як вирішену",
            TicketStatus.Resolved => "Повернути в роботу",
            _ => "Змінити статус"
        };
    }

    // Виконує операцію та повідомляє користувача, якщо виникла помилка.
    private void ExecuteSafely(Action action)
    {
        try
        {
            action();
            RefreshTickets();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                exception.Message,
                "Не вдалося виконати операцію",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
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

    // Модель рядка таблиці з готовими для показу українськими назвами.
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
        public bool IsOverdue { get; init; }
    }
}
