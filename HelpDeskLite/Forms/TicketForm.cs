using HelpDeskLite.Models;

namespace HelpDeskLite.Forms;

// Форма створення та редагування заявки.
public sealed class TicketForm : Form
{
    private readonly Ticket? _originalTicket;

    private readonly TextBox _requesterTextBox = new();
    private readonly TextBox _titleTextBox = new();
    private readonly TextBox _descriptionTextBox = new();
    private readonly ComboBox _categoryComboBox = new();
    private readonly ComboBox _priorityComboBox = new();
    private readonly DateTimePicker _deadlinePicker = new();

    public Ticket Ticket { get; private set; } = new();

    public TicketForm(Ticket? ticket = null)
    {
        _originalTicket = ticket?.Copy();

        Text = _originalTicket is null ? "Створення заявки" : "Редагування заявки";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(560, 490);

        BuildForm();
        FillFields();
        ThemeManager.Apply(this);
    }

    // Створює розмітку вікна та додає елементи керування.
    private void BuildForm()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            ColumnCount = 2,
            RowCount = 7
        };

        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        _requesterTextBox.MaxLength = 80;
        _titleTextBox.MaxLength = 100;
        _descriptionTextBox.MaxLength = 1000;
        _descriptionTextBox.Multiline = true;
        _descriptionTextBox.ScrollBars = ScrollBars.Vertical;
        _descriptionTextBox.Dock = DockStyle.Fill;

        _deadlinePicker.Format = DateTimePickerFormat.Custom;
        _deadlinePicker.CustomFormat = "dd.MM.yyyy";
        _deadlinePicker.ShowCheckBox = true;
        _deadlinePicker.Checked = false;

        ConfigureComboBox(_categoryComboBox, new[]
        {
            new ComboOption<TicketCategory>(TicketCategory.Software, "Програмне забезпечення"),
            new ComboOption<TicketCategory>(TicketCategory.Hardware, "Обладнання"),
            new ComboOption<TicketCategory>(TicketCategory.Network, "Мережа"),
            new ComboOption<TicketCategory>(TicketCategory.Other, "Інше")
        });

        ConfigureComboBox(_priorityComboBox, new[]
        {
            new ComboOption<TicketPriority>(TicketPriority.Low, "Низький"),
            new ComboOption<TicketPriority>(TicketPriority.Medium, "Середній"),
            new ComboOption<TicketPriority>(TicketPriority.High, "Високий")
        });

        AddField(layout, 0, "Заявник:", _requesterTextBox);
        AddField(layout, 1, "Тема:", _titleTextBox);
        AddField(layout, 2, "Категорія:", _categoryComboBox);
        AddField(layout, 3, "Пріоритет:", _priorityComboBox);
        AddField(layout, 4, "Опис проблеми:", _descriptionTextBox);
        AddField(layout, 5, "Термін виконання:", _deadlinePicker);

        var saveButton = new Button
        {
            Text = "Зберегти",
            Width = 110,
            DialogResult = DialogResult.None
        };
        saveButton.Click += (_, _) => SaveTicket();

        var cancelButton = new Button
        {
            Text = "Скасувати",
            Width = 110,
            DialogResult = DialogResult.Cancel
        };

        var buttonsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };

        buttonsPanel.Controls.Add(cancelButton);
        buttonsPanel.Controls.Add(saveButton);
        layout.Controls.Add(buttonsPanel, 0, 6);
        layout.SetColumnSpan(buttonsPanel, 2);

        Controls.Add(layout);
        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    // Додає підпис і поле вводу до відповідного рядка таблиці.
    private static void AddField(
        TableLayoutPanel layout,
        int row,
        string labelText,
        Control input)
    {
        var label = new Label
        {
            Text = labelText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = false
        };

        input.Dock = DockStyle.Fill;
        layout.Controls.Add(label, 0, row);
        layout.Controls.Add(input, 1, row);
    }

    // Додає варіанти до списку без прив'язки до джерела даних.
    // Це гарантує, що елементи вже існують до вибору початкового значення.
    private static void ConfigureComboBox<T>(
        ComboBox comboBox,
        IEnumerable<ComboOption<T>> options)
    {
        comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        comboBox.DisplayMember = nameof(ComboOption<T>.Text);
        comboBox.Items.AddRange(options.Cast<object>().ToArray());
    }

    // Заповнює поля та вибирає початкові значення для нової або наявної заявки.
    private void FillFields()
    {
        if (_originalTicket is null)
        {
            SelectIndexIfAvailable(_categoryComboBox, 0);
            SelectIndexIfAvailable(_priorityComboBox, 1);
            return;
        }

        _requesterTextBox.Text = _originalTicket.RequesterName;
        _titleTextBox.Text = _originalTicket.Title;
        _descriptionTextBox.Text = _originalTicket.Description;

        SelectOption(_categoryComboBox, _originalTicket.Category);
        SelectOption(_priorityComboBox, _originalTicket.Priority);

        if (_originalTicket.Deadline.HasValue)
        {
            _deadlinePicker.Value = _originalTicket.Deadline.Value.Date;
            _deadlinePicker.Checked = true;
        }
    }

    // Вибирає початковий елемент лише тоді, коли такий елемент існує.
    private static void SelectIndexIfAvailable(ComboBox comboBox, int index)
    {
        if (index >= 0 && index < comboBox.Items.Count)
        {
            comboBox.SelectedIndex = index;
        }
    }

    // Вибирає елемент списку за значенням переліку enum.
    private static void SelectOption<T>(ComboBox comboBox, T value)
    {
        for (int index = 0; index < comboBox.Items.Count; index++)
        {
            if (comboBox.Items[index] is ComboOption<T> option &&
                EqualityComparer<T>.Default.Equals(option.Value, value))
            {
                comboBox.SelectedIndex = index;
                return;
            }
        }
    }

    // Перевіряє введені дані та повертає готову модель заявки.
    private void SaveTicket()
    {
        if (string.IsNullOrWhiteSpace(_requesterTextBox.Text) ||
            string.IsNullOrWhiteSpace(_titleTextBox.Text))
        {
            MessageBox.Show(
                "Заповніть ім'я заявника та тему проблеми.",
                "Не всі обов'язкові поля заповнені",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        if (_categoryComboBox.SelectedItem is not ComboOption<TicketCategory> selectedCategory ||
            _priorityComboBox.SelectedItem is not ComboOption<TicketPriority> selectedPriority)
        {
            MessageBox.Show(
                "Оберіть категорію та пріоритет заявки.",
                "Не вибрано параметри заявки",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        Ticket = new Ticket
        {
            Id = _originalTicket?.Id ?? Guid.NewGuid(),
            RequesterName = _requesterTextBox.Text.Trim(),
            Title = _titleTextBox.Text.Trim(),
            Description = _descriptionTextBox.Text.Trim(),
            Category = selectedCategory.Value,
            Priority = selectedPriority.Value,
            Status = _originalTicket?.Status ?? TicketStatus.New,
            CreatedAt = _originalTicket?.CreatedAt ?? DateTime.Now,
            UpdatedAt = _originalTicket?.UpdatedAt,
            Deadline = _deadlinePicker.Checked ? _deadlinePicker.Value.Date : null
        };

        DialogResult = DialogResult.OK;
        Close();
    }

    private sealed record ComboOption<T>(T Value, string Text);
}
