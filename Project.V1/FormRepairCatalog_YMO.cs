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
    private IReadOnlyDictionary<RepairStatus, int> counts = new Dictionary<RepairStatus, int>();
    private List<RepairOrder> orders = [];
    private string? currentPath;
    private bool dirty;
    private const string CsvFilter = "Файлы CSV (*.csv)|*.csv";

    public FormRepairCatalog_YMO()
    {
        Name = nameof(FormRepairCatalog_YMO);
        ClientSize = new(1150, 620);
        MinimumSize = new(780, 470);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Font;
        // Меню и панель инструментов используют одни и те же обработчики.
        MenuStrip menuMain_YMO = new() { Name = "menuMain_YMO" };
        ToolStrip toolsOrders_YMO = new() { Name = "toolsOrders_YMO", GripStyle = ToolStripGripStyle.Hidden };
        ToolStripMenuItem menuFile_YMO = new("Файл") { Name = "menuFile_YMO" };
        ToolStripMenuItem menuOrders_YMO = new("Заказы") { Name = "menuOrders_YMO" };
        ToolStripMenuItem menuHelp_YMO = new("Справка") { Name = "menuHelp_YMO" };

        AddCommand(menuFile_YMO, "Open", "Открыть", Open, Keys.Control | Keys.O, "Загрузить журнал из CSV");
        AddCommand(menuFile_YMO, "Save", "Сохранить", () => Save(), Keys.Control | Keys.S, "Записать весь журнал в CSV");
        AddCommand(menuFile_YMO, "SaveAs", "Сохранить как…", () => Save(true));
        AddCommand(menuFile_YMO, "Exit", "Выход", Close);
        AddCommand(menuOrders_YMO, "Add", "Добавить", () => Edit(null), Keys.Control | Keys.N, "Создать заказ");
        AddCommand(menuOrders_YMO, "Edit", "Редактировать", EditSelected, hint: "Изменить выбранный заказ");
        AddCommand(menuOrders_YMO, "Delete", "Удалить", DeleteSelected, hint: "Удалить выбранный заказ");
        AddCommand(menuHelp_YMO, "Guide", "Руководство", ShowGuide, Keys.F1);
        AddCommand(menuHelp_YMO, "About", "О программе", () => MessageBox.Show(this,
            "Авторемонтные мастерские\nТюменский индустриальный университет\nСпринт 7, вариант 1\nЯмпольский Матвей Олегович",
            "О программе", MessageBoxButtons.OK, MessageBoxIcon.Information));
        menuMain_YMO.Items.AddRange([menuFile_YMO, menuOrders_YMO, menuHelp_YMO]);
        MainMenuStrip = menuMain_YMO;
        // Поиск и смена статуса сразу обновляют таблицу.
        textSearch_YMO.TextBox.Name = "inputSearch_YMO";
        textSearch_YMO.TextBox.PlaceholderText = "Поиск по заказам";
        comboStatus_YMO.ComboBox.Name = "inputStatus_YMO";
        comboStatus_YMO.Items.Add("Все статусы");
        comboStatus_YMO.Items.AddRange(Statuses.Select(StatusText).ToArray());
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
        gridOrders_YMO.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditSelected(); };
        // Слева журнал, справа диаграмма, внизу числовая сводка.
        panelChart_YMO.Paint += PaintChart;
        panelChart_YMO.SizeChanged += (_, _) => panelChart_YMO.Invalidate();

        StatusStrip statusSummary_YMO = new() { Name = "statusSummary_YMO" };
        statusSummary_YMO.Items.Add(labelStatistics_YMO);
        Controls.AddRange([gridOrders_YMO, panelChart_YMO, toolsOrders_YMO, menuMain_YMO, statusSummary_YMO]);
        FormClosing += (_, e) => e.Cancel = !ConfirmChanges();
        RefreshOrders();
        // Подсказка добавляет кнопку панели для соответствующей команды меню.
        void AddCommand(ToolStripMenuItem menu, string name, string text, Action action,
            Keys shortcut = Keys.None, string? hint = null)
        {
            ToolStripMenuItem item = new(text) { Name = $"menu{name}_YMO", ShortcutKeys = shortcut };
            item.Click += (_, _) => action();
            menu.DropDownItems.Add(item);
            if (hint is null)
                return;

            ToolStripButton button = new(text) { Name = $"tool{name}_YMO", ToolTipText = hint };
            button.Click += (_, _) => action();
            toolsOrders_YMO.Items.Add(button);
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
        SortOrder direction = gridOrders_YMO.SortOrder;
        gridOrders_YMO.Rows.Clear();
        foreach (RepairOrder order in visible)
        {
            int row = gridOrders_YMO.Rows.Add(order.Id, order.Date.ToDateTime(TimeOnly.MinValue), order.Workshop,
                order.Mechanic, order.Owner, order.Plate, order.Car, order.Work, order.Cost, StatusText(order.Status));
            gridOrders_YMO.Rows[row].Tag = order;
        }

        if (sort is not null && direction != SortOrder.None)
            gridOrders_YMO.Sort(sort, direction == SortOrder.Ascending
                ? System.ComponentModel.ListSortDirection.Ascending : System.ComponentModel.ListSortDirection.Descending);

        RepairStatistics stats = RepairCatalog.Summarize(visible);
        labelStatistics_YMO.Text = $"Заказов: {stats.Count} из {orders.Count}    Сумма: {stats.Total:N2} ₽    " +
            $"Среднее: {stats.Average:N2} ₽    Мин.: {stats.Min:N2} ₽    Макс.: {stats.Max:N2} ₽";
        counts = RepairCatalog.CountByStatus(visible);
        panelChart_YMO.Invalidate();
        Text = "Авторемонтные мастерские — " + (currentPath is null ? "Новый журнал" : Path.GetFileName(currentPath))
            + (dirty ? " *" : "");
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
    private bool ConfirmChanges()
    {
        if (!dirty)
            return true;
        DialogResult choice = MessageBox.Show(this, "Сохранить изменения журнала?", "Несохранённые изменения",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        return choice == DialogResult.No || (choice == DialogResult.Yes && Save());
    }

    // Заменяем текущий журнал только после успешного чтения CSV.
    private void Open()
    {
        using OpenFileDialog dialog = new() { Title = "Открыть журнал ремонтов", Filter = CsvFilter };
        if (dialog.ShowDialog(this) != DialogResult.OK || !ConfirmChanges())
            return;
        try
        {
            orders = RepairCatalog.Load(dialog.FileName);
            currentPath = dialog.FileName;
            dirty = false;
            textSearch_YMO.Clear();
            comboStatus_YMO.SelectedIndex = 0;
            RefreshOrders();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            MessageBox.Show(this, error.Message, "Ошибка чтения CSV", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // Сохраняем полный журнал. При первом сохранении выбираем путь.
    private bool Save(bool saveAs = false)
    {
        string? target = currentPath;
        if (target is null || saveAs)
        {
            using SaveFileDialog dialog = new()
            {
                Title = "Сохранить журнал ремонтов", FileName = target is null ? "Repairs.csv" : Path.GetFileName(target),
                Filter = CsvFilter, DefaultExt = "csv", OverwritePrompt = true
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return false;
            target = dialog.FileName;
        }

        try
        {
            RepairCatalog.Save(target, orders);
            currentPath = target;
            dirty = false;
            RefreshOrders();
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, error.Message, "Ошибка сохранения CSV", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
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
    private void ShowGuide() => MessageBox.Show(this,
        "Откройте CSV или добавьте первый заказ. Для редактирования дважды щёлкните строку.\n\n" +
        "Введите текст и выберите статус для фильтрации. Нажмите на заголовок столбца для сортировки. " +
        "Статистика и диаграмма отражают видимые заказы.\n\n" +
        "Команда «Сохранить» записывает весь журнал, включая скрытые фильтром строки.",
        "Краткое руководство", MessageBoxButtons.OK, MessageBoxIcon.Information);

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
