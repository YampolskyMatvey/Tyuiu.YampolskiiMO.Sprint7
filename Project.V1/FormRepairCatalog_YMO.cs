using System.ComponentModel;
using Tyuiu.YampolskiiMO.Sprint7.Project.V1.Lib;

namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1;

public sealed class FormRepairCatalog_YMO : Form
{
    // Элементы главного окна и состояние журнала.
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
    private static readonly RepairStatus[] Statuses = Enum.GetValues<RepairStatus>();
    private IReadOnlyDictionary<RepairStatus, int> counts = RepairCatalog.CountByStatus([]);
    private List<RepairOrder> orders = [];
    private string? currentPath;
    private bool dirty;
    private enum CsvAction { Open, Save, SaveAs }

    public FormRepairCatalog_YMO()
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
        FormClosing += (_, e) => e.Cancel = !ConfirmChanges();
        RefreshOrders();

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

    // Берём исходный заказ из выбранной строки таблицы.
    private RepairOrder? Selected => gridOrders_YMO.CurrentRow?.Tag as RepairOrder;

    // Показываем выборку и пересчитываем сводку, сохраняя сортировку.
    private void RefreshOrders()
    {
        RepairStatus? status = comboStatus_YMO.SelectedIndex > 0 ? Statuses[comboStatus_YMO.SelectedIndex - 1] : null;
        RepairOrder[] visible = RepairCatalog.Find(orders, textSearch_YMO.Text, status).ToArray();
        DataGridViewColumn? sort = gridOrders_YMO.SortedColumn;
        var direction = gridOrders_YMO.SortOrder == SortOrder.Descending
            ? ListSortDirection.Descending : ListSortDirection.Ascending;
        gridOrders_YMO.Rows.Clear();
        foreach (RepairOrder order in visible)
        {
            int row = gridOrders_YMO.Rows.Add(order.Id, order.Date.ToDateTime(TimeOnly.MinValue), order.Workshop,
                order.Mechanic, order.Owner, order.Plate, order.Car, order.Work, order.Cost, StatusText(order.Status));
            gridOrders_YMO.Rows[row].Tag = order;
        }

        if (sort is not null)
            gridOrders_YMO.Sort(sort, direction);

        RepairStatistics stats = RepairCatalog.Summarize(visible);
        labelStatistics_YMO.Text = $"Заказов: {stats.Count} из {orders.Count}    Сумма: {stats.Total:N2} ₽    " +
            $"Среднее: {stats.Average:N2} ₽    Мин.: {stats.Min:N2} ₽    Макс.: {stats.Max:N2} ₽";
        counts = RepairCatalog.CountByStatus(visible);
        panelChart_YMO.Invalidate();
        UpdateTitle();
    }

    private void EditSelected()
    {
        if (Selected is RepairOrder order)
            Edit(order);
    }

    // Один диалог используется и для нового, и для существующего заказа.
    private void Edit(RepairOrder? order)
    {
        int id = order?.Id ?? Enumerable.Range(1, orders.Count + 1).Except(orders.Select(item => item.Id)).First();
        using FormRepairOrder_YMO form = new(id, order);
        if (form.ShowDialog(this) != DialogResult.OK || form.Order is null)
            return;

        if (order is null)
            orders.Add(form.Order);
        else
            orders[orders.IndexOf(order)] = form.Order;
        MarkChanged();
    }

    // Удаляем выбранный заказ после подтверждения.
    private void DeleteSelected()
    {
        if (Selected is not RepairOrder order || MessageBox.Show(this, $"Удалить заказ №{order.Id}?",
            "Удаление заказа", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        orders.Remove(order);
        MarkChanged();
    }

    // Обновляем таблицу после правок и отмечаем, что журнал нужно сохранить.
    private void MarkChanged()
    {
        dirty = true;
        RefreshOrders();
    }

    // Перед закрытием или открытием другого файла предлагаем сохранить правки.
    private bool ConfirmChanges() =>
        !dirty || MessageBox.Show(this, "Сохранить изменения журнала?", "Несохранённые изменения",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question) switch
        {
            DialogResult.No => true,
            DialogResult.Yes => UseCsv(CsvAction.Save),
            _ => false
        };

    // Команды CSV различаются выбором пути и операцией с журналом.
    private bool UseCsv(CsvAction action)
    {
        bool saving = action != CsvAction.Open;
        string? path = action == CsvAction.Save ? currentPath : null;
        if (path is null)
        {
            using FileDialog dialog = saving
                ? new SaveFileDialog { Title = "Сохранить журнал ремонтов", DefaultExt = "csv", FileName = currentPath ?? "Repairs.csv" }
                : new OpenFileDialog { Title = "Открыть журнал ремонтов" };
            dialog.Filter = "Файлы CSV (*.csv)|*.csv";
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return false;
            path = dialog.FileName;
        }

        if (!saving && !ConfirmChanges())
            return false;

        // Новый путь и отметка о сохранении появляются только после успешной операции.
        try
        {
            if (saving)
                RepairCatalog.Save(path, orders);
            else
                orders = RepairCatalog.Load(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            string title = saving ? "Ошибка сохранения CSV" : "Ошибка чтения CSV";
            MessageBox.Show(this, error.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }

        currentPath = path;
        dirty = false;
        if (saving)
            UpdateTitle();
        else
        {
            textSearch_YMO.Clear();
            comboStatus_YMO.SelectedIndex = 0;
            RefreshOrders();
        }
        return true;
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

    private void UpdateTitle() =>
        Text = $"Авторемонтные мастерские — {Path.GetFileName(currentPath) ?? "Новый журнал"}{(dirty ? " *" : "")}";

    // Отображаем русские названия вместо внутренних значений статуса.
    internal static string StatusText(RepairStatus status) => status switch
    {
        RepairStatus.Planned => "Запланирован",
        RepairStatus.InProgress => "В работе",
        RepairStatus.Completed => "Завершён",
        _ => status.ToString()
    };
}
