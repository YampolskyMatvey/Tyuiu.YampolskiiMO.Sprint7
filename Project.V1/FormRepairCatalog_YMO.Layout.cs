using Tyuiu.YampolskiiMO.Sprint7.Project.V1.Lib;

namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1;

// Здесь описаны элементы главного окна и их привязка к командам.
public sealed partial class FormRepairCatalog_YMO
{
    private readonly DataGridView gridOrders_YMO = new()
    {
        Name = "gridOrders_YMO", Dock = DockStyle.Fill, ReadOnly = true,
        AllowUserToAddRows = false, MultiSelect = false,
        RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells, BackgroundColor = SystemColors.Window
    };
    private readonly ToolStripTextBox textSearch_YMO = new() { Name = "textSearch_YMO", AutoSize = false, Width = 180, ToolTipText = "Поиск по заказам" };
    private readonly ToolStripComboBox comboStatus_YMO = new() { Name = "comboStatus_YMO", DropDownStyle = ComboBoxStyle.DropDownList, ToolTipText = "Фильтр по статусу" };
    private readonly ToolStripStatusLabel labelStatistics_YMO = new() { Name = "labelStatistics_YMO" };
    private readonly Panel panelChart_YMO = new() { Name = "panelChart_YMO", Dock = DockStyle.Right, Width = 235, BackColor = Color.White };

    private void InitializeLayout()
    {
        Name = nameof(FormRepairCatalog_YMO);
        ClientSize = new(1150, 620);
        MinimumSize = new(780, 470);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Font;
        // Одна команда создаёт пункт меню и, если нужна подсказка, кнопку.
        MenuStrip menuMain_YMO = new() { Name = "menuMain_YMO" };
        ToolStrip toolsOrders_YMO = new() { Name = "toolsOrders_YMO", GripStyle = ToolStripGripStyle.Hidden };
        menuMain_YMO.Items.AddRange([
            Menu("File", "Файл",
                Command("Open", "Открыть", () => UseCsv(CsvAction.Open), Keys.Control | Keys.O, "Загрузить журнал из CSV"),
                Command("Save", "Сохранить", () => UseCsv(CsvAction.Save), Keys.Control | Keys.S, "Записать весь журнал в CSV"),
                Command("SaveAs", "Сохранить как…", () => UseCsv(CsvAction.SaveAs)), Command("Exit", "Выход", Close)),
            Menu("Orders", "Заказы",
                Command("Add", "Добавить", () => Edit(null), Keys.Control | Keys.N, "Создать заказ"),
                Command("Edit", "Редактировать", EditSelected, hint: "Изменить выбранный заказ"),
                Command("Delete", "Удалить", DeleteSelected, hint: "Удалить выбранный заказ")),
            Menu("Help", "Справка", Command("Guide", "Руководство", ShowGuide, Keys.F1),
                Command("About", "О программе", () => ShowInfo("О программе",
                    "Авторемонтные мастерские\nТюменский индустриальный университет\nСпринт 7, вариант 1\nЯмпольский Матвей Олегович")))
        ]);
        MainMenuStrip = menuMain_YMO;

        // Поиск и смена статуса сразу обновляют таблицу.
        textSearch_YMO.TextBox.Name = "inputSearch_YMO";
        textSearch_YMO.TextBox.PlaceholderText = "Поиск по заказам";
        comboStatus_YMO.ComboBox.Name = "inputStatus_YMO";
        comboStatus_YMO.Items.AddRange(["Все статусы", .. Statuses.Select(StatusText)]);
        comboStatus_YMO.SelectedIndex = 0;
        toolsOrders_YMO.Items.AddRange([textSearch_YMO, comboStatus_YMO]);
        textSearch_YMO.TextChanged += (_, _) => RefreshOrders();
        comboStatus_YMO.SelectedIndexChanged += (_, _) => RefreshOrders();
        // Задаём имена, подписи и форматы столбцов.
        (string Name, string Caption, string? Format)[] columns =
        [
            ("Id", "№", null), ("Date", "Дата", "dd.MM.yyyy"), ("Workshop", "Мастерская", null),
            ("Mechanic", "Механик", null), ("Owner", "Владелец", null), ("Plate", "Госномер", null),
            ("Car", "Автомобиль", null), ("Work", "Работа", null), ("Cost", "Стоимость, ₽", "N2"),
            ("Status", "Статус", null)
        ];
        foreach (var column in columns)
            gridOrders_YMO.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = $"column{column.Name}_YMO", HeaderText = column.Caption, ToolTipText = "Нажмите для сортировки",
                DefaultCellStyle = new() { Format = column.Format ?? "" },
                SortMode = DataGridViewColumnSortMode.Automatic
            });
        gridOrders_YMO.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                EditSelected();
        };
        // Слева журнал, справа диаграмма, внизу числовая сводка.
        panelChart_YMO.Paint += PaintChart;
        panelChart_YMO.SizeChanged += (_, _) => panelChart_YMO.Invalidate();

        StatusStrip statusSummary_YMO = new() { Name = "statusSummary_YMO" };
        statusSummary_YMO.Items.Add(labelStatistics_YMO);
        Controls.AddRange([gridOrders_YMO, panelChart_YMO, toolsOrders_YMO, menuMain_YMO, statusSummary_YMO]);

        static ToolStripMenuItem Menu(string name, string text, params ToolStripItem[] items) =>
            new(text, null, items) { Name = $"menu{name}_YMO" };

        ToolStripMenuItem Command(string name, string text, Action action, Keys shortcut = Keys.None, string? hint = null)
        {
            EventHandler onClick = (_, _) => action();
            if (hint is not null)
                toolsOrders_YMO.Items.Add(new ToolStripButton(text, null, onClick) { Name = $"tool{name}_YMO", ToolTipText = hint });
            return new ToolStripMenuItem(text, null, onClick, shortcut) { Name = $"menu{name}_YMO" };
        }
    }

    // Рисуем полосы: длина каждой пропорциональна количеству заказов.
    private void PaintChart(object? sender, PaintEventArgs e)
    {
        e.Graphics.DrawString("Заказы по статусам", Font, SystemBrushes.WindowText, 10, 12);
        int maximum = Math.Max(1, counts.Values.DefaultIfEmpty().Max());
        int width = Math.Max(0, panelChart_YMO.ClientSize.Width - 28);
        for (int i = 0; i < Statuses.Length; i++)
        {
            int count = counts.GetValueOrDefault(Statuses[i]);
            int y = 46 + 62 * i;
            e.Graphics.DrawString($"{StatusText(Statuses[i])}  ·  {count}", Font, SystemBrushes.WindowText, 10, y);
            e.Graphics.FillRectangle(Brushes.Gainsboro, 10, y + 23, width, 16);
            e.Graphics.FillRectangle(Brushes.SteelBlue, 10, y + 23, width * ((float)count / maximum), 16);
        }
    }

    // Краткое руководство открывается из меню и по F1.
    private void ShowGuide() => ShowInfo("Краткое руководство",
        """
        Откройте CSV или добавьте заказ. Для редактирования дважды щёлкните строку.
        Используйте поиск, фильтр по статусу и сортировку по заголовкам столбцов.
        Сводка и диаграмма считают видимые заказы. Сохранение записывает весь журнал.
        """);

    private void ShowInfo(string title, string message) =>
        MessageBox.Show(this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    // Отображаем русские названия вместо внутренних значений статуса.
    internal static string StatusText(RepairStatus status) => status switch
    {
        RepairStatus.Planned => "Запланирован",
        RepairStatus.InProgress => "В работе",
        RepairStatus.Completed => "Завершён",
        _ => status.ToString()
    };
}
