using System.Text.Json;
using HelpDeskLite.Models;

namespace HelpDeskLite.Forms;

// Зберігає вибрану тему та застосовує її до всіх елементів інтерфейсу.
public static class ThemeManager
{
    private static string? _settingsFilePath;
    private static bool _isDark;

    private static readonly ThemePalette LightPalette = new(
        FormBackground: Color.FromArgb(243, 246, 250),
        Surface: Color.White,
        InputBackground: Color.White,
        Text: Color.FromArgb(32, 40, 52),
        MutedText: Color.FromArgb(99, 112, 130),
        Border: Color.FromArgb(213, 221, 232),
        ButtonBackground: Color.FromArgb(232, 238, 246),
        ButtonText: Color.FromArgb(35, 48, 66),
        ButtonHover: Color.FromArgb(218, 229, 243),
        GridBackground: Color.White,
        GridHeaderBackground: Color.FromArgb(232, 238, 246),
        GridAlternateBackground: Color.FromArgb(247, 249, 252),
        GridSelectedBackground: Color.FromArgb(219, 232, 250),
        OverdueBackground: Color.FromArgb(252, 226, 228),
        OverdueText: Color.FromArgb(139, 35, 43),
        LowPriorityBackground: Color.FromArgb(197, 232, 207),
        LowPriorityText: Color.FromArgb(25, 91, 45),
        MediumPriorityBackground: Color.FromArgb(255, 226, 166),
        MediumPriorityText: Color.FromArgb(112, 70, 0),
        HighPriorityBackground: Color.FromArgb(246, 194, 201),
        HighPriorityText: Color.FromArgb(132, 28, 43));

    private static readonly ThemePalette DarkPalette = new(
        FormBackground: Color.FromArgb(23, 27, 36),
        Surface: Color.FromArgb(31, 38, 50),
        InputBackground: Color.FromArgb(37, 46, 61),
        Text: Color.FromArgb(237, 241, 248),
        MutedText: Color.FromArgb(169, 181, 199),
        Border: Color.FromArgb(57, 70, 89),
        ButtonBackground: Color.FromArgb(43, 54, 71),
        ButtonText: Color.FromArgb(239, 243, 250),
        ButtonHover: Color.FromArgb(55, 71, 94),
        GridBackground: Color.FromArgb(27, 34, 45),
        GridHeaderBackground: Color.FromArgb(39, 50, 67),
        GridAlternateBackground: Color.FromArgb(34, 43, 57),
        GridSelectedBackground: Color.FromArgb(52, 68, 91),
        OverdueBackground: Color.FromArgb(83, 43, 53),
        OverdueText: Color.FromArgb(255, 218, 223),
        LowPriorityBackground: Color.FromArgb(36, 88, 62),
        LowPriorityText: Color.FromArgb(222, 255, 235),
        MediumPriorityBackground: Color.FromArgb(104, 77, 31),
        MediumPriorityText: Color.FromArgb(255, 241, 198),
        HighPriorityBackground: Color.FromArgb(111, 47, 60),
        HighPriorityText: Color.FromArgb(255, 225, 230));

    public static bool IsDark => _isDark;

    public static ThemePalette Palette => _isDark ? DarkPalette : LightPalette;

    // Завантажує тему з налаштувань користувача; за замовчуванням використовується світла тема.
    public static void Initialize(string settingsFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(settingsFilePath);
        _settingsFilePath = settingsFilePath;
        _isDark = false;

        try
        {
            if (!File.Exists(_settingsFilePath))
            {
                return;
            }

            ThemeSettings? settings = JsonSerializer.Deserialize<ThemeSettings>(
                File.ReadAllText(_settingsFilePath));

            _isDark = string.Equals(settings?.Theme, "dark", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // Пошкоджені налаштування не повинні заважати запуску програми.
            _isDark = false;
        }
    }

    // Перемикає тему та зберігає вибір для наступного запуску.
    public static void Toggle()
    {
        _isDark = !_isDark;
        SaveSettings();
    }

    // Застосовує кольори до вікна та всіх дочірніх елементів.
    public static void Apply(Form form)
    {
        ArgumentNullException.ThrowIfNull(form);
        ApplyControl(form, Palette);
    }

    // Повертає контрастні кольори для позначення конкретного пріоритету.
    public static (Color Background, Color Foreground) GetPriorityColors(TicketPriority priority)
    {
        return priority switch
        {
            TicketPriority.High => (Palette.HighPriorityBackground, Palette.HighPriorityText),
            TicketPriority.Medium => (Palette.MediumPriorityBackground, Palette.MediumPriorityText),
            _ => (Palette.LowPriorityBackground, Palette.LowPriorityText)
        };
    }

    private static void ApplyControl(Control control, ThemePalette palette)
    {
        switch (control)
        {
            case Form form:
                form.BackColor = palette.FormBackground;
                form.ForeColor = palette.Text;
                break;

            case DataGridView grid:
                ApplyGridTheme(grid, palette);
                break;

            case Button button:
                button.UseVisualStyleBackColor = false;
                button.FlatStyle = FlatStyle.Flat;
                button.BackColor = palette.ButtonBackground;
                button.ForeColor = palette.ButtonText;
                button.FlatAppearance.BorderColor = palette.Border;
                button.FlatAppearance.MouseOverBackColor = palette.ButtonHover;
                break;

            case TextBox textBox:
                textBox.BackColor = palette.InputBackground;
                textBox.ForeColor = palette.Text;
                textBox.BorderStyle = BorderStyle.FixedSingle;
                break;

            case ComboBox comboBox:
                comboBox.BackColor = palette.InputBackground;
                comboBox.ForeColor = palette.Text;
                comboBox.FlatStyle = FlatStyle.Flat;
                break;

            case DateTimePicker datePicker:
                datePicker.CalendarMonthBackground = palette.InputBackground;
                datePicker.CalendarForeColor = palette.Text;
                datePicker.CalendarTitleBackColor = palette.GridHeaderBackground;
                datePicker.CalendarTitleForeColor = palette.Text;
                datePicker.CalendarTrailingForeColor = palette.MutedText;
                break;

            case ListBox listBox:
                listBox.BackColor = palette.InputBackground;
                listBox.ForeColor = palette.Text;
                listBox.BorderStyle = BorderStyle.FixedSingle;
                break;

            case TabControl tabControl:
                tabControl.BackColor = palette.Surface;
                tabControl.ForeColor = palette.Text;
                break;

            case TabPage tabPage:
                tabPage.BackColor = palette.Surface;
                tabPage.ForeColor = palette.Text;
                break;

            case Label label:
                label.ForeColor = palette.Text;
                if (label.Tag is TicketPriority priority)
                {
                    (Color background, Color foreground) = GetPriorityColors(priority);
                    label.BackColor = background;
                    label.ForeColor = foreground;
                    label.BorderStyle = BorderStyle.FixedSingle;
                }
                else
                {
                    label.BackColor = Color.Transparent;
                }
                break;

            case CheckBox checkBox:
                checkBox.BackColor = Color.Transparent;
                checkBox.ForeColor = palette.Text;
                break;

            case RadioButton radioButton:
                radioButton.BackColor = Color.Transparent;
                radioButton.ForeColor = palette.Text;
                break;

            case GroupBox groupBox:
                groupBox.BackColor = palette.Surface;
                groupBox.ForeColor = palette.Text;
                break;

            case Panel panel:
                panel.BackColor = palette.Surface;
                panel.ForeColor = palette.Text;
                break;

            default:
                control.BackColor = palette.Surface;
                control.ForeColor = palette.Text;
                break;
        }

        foreach (Control child in control.Controls)
        {
            ApplyControl(child, palette);
        }
    }

    // Налаштовує кольори таблиці окремо від решти елементів інтерфейсу.
    private static void ApplyGridTheme(DataGridView grid, ThemePalette palette)
    {
        grid.EnableHeadersVisualStyles = false;
        grid.BackgroundColor = palette.GridBackground;
        grid.GridColor = palette.Border;
        grid.BorderStyle = BorderStyle.FixedSingle;

        grid.ColumnHeadersDefaultCellStyle.BackColor = palette.GridHeaderBackground;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = palette.Text;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = palette.GridHeaderBackground;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = palette.Text;

        grid.DefaultCellStyle.BackColor = palette.GridBackground;
        grid.DefaultCellStyle.ForeColor = palette.Text;
        grid.DefaultCellStyle.SelectionBackColor = palette.GridSelectedBackground;
        grid.DefaultCellStyle.SelectionForeColor = palette.Text;

        grid.AlternatingRowsDefaultCellStyle.BackColor = palette.GridAlternateBackground;
        grid.RowsDefaultCellStyle.ForeColor = palette.Text;
    }

    // Атомарно зберігає налаштування, щоб не пошкодити файл при перериванні запису.
    private static void SaveSettings()
    {
        if (string.IsNullOrWhiteSpace(_settingsFilePath))
        {
            return;
        }

        string? directory = Path.GetDirectoryName(_settingsFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string temporaryPath = _settingsFilePath + ".tmp";
        string json = JsonSerializer.Serialize(new ThemeSettings
        {
            Theme = _isDark ? "dark" : "light"
        });

        try
        {
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, _settingsFilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private sealed class ThemeSettings
    {
        public string Theme { get; init; } = "light";
    }
}

// Набір кольорів, що використовується всіма вікнами програми.
public sealed record ThemePalette(
    Color FormBackground,
    Color Surface,
    Color InputBackground,
    Color Text,
    Color MutedText,
    Color Border,
    Color ButtonBackground,
    Color ButtonText,
    Color ButtonHover,
    Color GridBackground,
    Color GridHeaderBackground,
    Color GridAlternateBackground,
    Color GridSelectedBackground,
    Color OverdueBackground,
    Color OverdueText,
    Color LowPriorityBackground,
    Color LowPriorityText,
    Color MediumPriorityBackground,
    Color MediumPriorityText,
    Color HighPriorityBackground,
    Color HighPriorityText);
