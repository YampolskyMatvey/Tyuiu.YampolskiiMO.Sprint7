using Tyuiu.YampolskiiMO.Sprint7.Project.V1.Lib;

namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1;

public sealed class FormRepairCatalog_YMO : Form
{
    private readonly DataGridView gridOrders_YMO = new()
    {
        Name = "gridOrders_YMO", Dock = DockStyle.Fill, ReadOnly = true,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, MultiSelect = false,
        RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells, BackgroundColor = SystemColors.Window
    };
    private readonly TextBox textSearch_YMO = new() { Name = "textSearch_YMO", Width = 260, PlaceholderText = "Поиск по заказам" };
    private readonly ComboBox comboStatus_YMO = new() { Name = "comboStatus_YMO", DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly ToolStripStatusLabel labelStatistics_YMO = new() { Name = "labelStatistics_YMO" };
    private readonly ToolTip toolTips_YMO = new();
    private readonly Panel panelChart_YMO = new() { Name = "panelChart_YMO", Dock = DockStyle.Fill, BackColor = Color.White };
    private readonly RepairStatus[] statuses = Enum.GetValues<RepairStatus>();
    private IReadOnlyDictionary<RepairStatus, int> counts = new Dictionary<RepairStatus, int>();
    private List<RepairOrder> orders = [];
    private string? currentPath;
    private bool dirty;

    public FormRepairCatalog_YMO()
    {
        Name = nameof(FormRepairCatalog_YMO);
        ClientSize = new(1150, 620);
        MinimumSize = new(780, 470);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Font;

        MenuStrip menuMain_YMO = new() { Name = "menuMain_YMO", Dock = DockStyle.Top };
        ToolStripMenuItem menuFile_YMO = new("Файл") { Name = "menuFile_YMO" };
        menuFile_YMO.DropDownItems.AddRange([
            Item("menuOpen_YMO", "Открыть…", Open, Keys.Control | Keys.O),
            Item("menuSave_YMO", "Сохранить", () => Save(), Keys.Control | Keys.S),
            Item("menuSaveAs_YMO", "Сохранить как…", () => Save(true)),
            Item("menuExit_YMO", "Выход", Close)]);
        ToolStripMenuItem menuOrders_YMO = new("Заказы") { Name = "menuOrders_YMO" };
        menuOrders_YMO.DropDownItems.AddRange([
            Item("menuAdd_YMO", "Добавить…", () => Edit(null), Keys.Control | Keys.N),
            Item("menuEdit_YMO", "Редактировать…", EditSelected),
            Item("menuDelete_YMO", "Удалить…", DeleteSelected)]);
        ToolStripMenuItem menuHelp_YMO = new("Справка") { Name = "menuHelp_YMO" };
        menuHelp_YMO.DropDownItems.AddRange([
            Item("menuGuide_YMO", "Руководство", ShowGuide, Keys.F1),
            Item("menuAbout_YMO", "О программе", () => MessageBox.Show(this,
                "Авторемонтные мастерские\nТюменский индустриальный университет\nСпринт 7, вариант 1\nЯмпольский Матвей Олегович",
                "О программе", MessageBoxButtons.OK, MessageBoxIcon.Information))]);
        menuMain_YMO.Items.AddRange([menuFile_YMO, menuOrders_YMO, menuHelp_YMO]);
        MainMenuStrip = menuMain_YMO;

        ToolStrip toolsOrders_YMO = new() { Name = "toolsOrders_YMO", Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        toolsOrders_YMO.Items.AddRange([
            Tool("toolOpen_YMO", "Открыть", "Загрузить журнал из CSV", Open),
            Tool("toolSave_YMO", "Сохранить", "Записать весь журнал в CSV", () => Save()),
            Tool("toolAdd_YMO", "Добавить", "Создать заказ на ремонт", () => Edit(null)),
            Tool("toolEdit_YMO", "Редактировать", "Изменить выбранный заказ", EditSelected),
            Tool("toolDelete_YMO", "Удалить", "Удалить выбранный заказ", DeleteSelected)]);

        FlowLayoutPanel panelFilters_YMO = new()
        {
            Name = "panelFilters_YMO", Dock = DockStyle.Top, AutoSize = true, Padding = new(8)
        };
        Label labelStatus_YMO = new() { Name = "labelStatus_YMO", Text = "Статус", AutoSize = true, Margin = new(12, 7, 3, 0) };
        Button buttonReset_YMO = new() { Name = "buttonReset_YMO", Text = "Сбросить", AutoSize = true };
        comboStatus_YMO.Items.Add("Все статусы");
        comboStatus_YMO.Items.AddRange(statuses.Select(StatusText).Cast<object>().ToArray());
        comboStatus_YMO.SelectedIndex = 0;
        panelFilters_YMO.Controls.AddRange([textSearch_YMO, labelStatus_YMO, comboStatus_YMO, buttonReset_YMO]);
        toolTips_YMO.SetToolTip(textSearch_YMO, "Введите номер, владельца, автомобиль, мастерскую, механика или вид работ.");
        toolTips_YMO.SetToolTip(comboStatus_YMO, "Оставить заказы с выбранным статусом.");
        toolTips_YMO.SetToolTip(buttonReset_YMO, "Показать все заказы.");
        textSearch_YMO.TextChanged += (_, _) => RefreshOrders();
        comboStatus_YMO.SelectedIndexChanged += (_, _) => RefreshOrders();
        buttonReset_YMO.Click += (_, _) => { textSearch_YMO.Clear(); comboStatus_YMO.SelectedIndex = 0; };

        string[] titles = ["№", "Дата", "Мастерская", "Механик", "Владелец", "Госномер", "Автомобиль", "Работа", "Стоимость, ₽", "Статус"];
        string[] names = ["Id", "Date", "Workshop", "Mechanic", "Owner", "Plate", "Car", "Work", "Cost", "Status"];
        for (int i = 0; i < names.Length; i++)
            gridOrders_YMO.Columns.Add(new DataGridViewTextBoxColumn
                { Name = $"column{names[i]}_YMO", HeaderText = titles[i], SortMode = DataGridViewColumnSortMode.Automatic });
        gridOrders_YMO.Columns[1].DefaultCellStyle.Format = "dd.MM.yyyy";
        gridOrders_YMO.Columns[8].DefaultCellStyle.Format = "N2";
        gridOrders_YMO.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditSelected(); };
        toolTips_YMO.SetToolTip(gridOrders_YMO, "Щёлкните заголовок для сортировки. Двойной щелчок по строке открывает заказ.");

        SplitContainer splitOrders_YMO = new()
        {
            Name = "splitOrders_YMO", Dock = DockStyle.Fill, Size = new(1100, 470),
            SplitterDistance = 815, Panel2MinSize = 235, FixedPanel = FixedPanel.Panel2
        };
        splitOrders_YMO.Panel1.Name = "panelOrders_YMO";
        splitOrders_YMO.Panel2.Name = "panelStatistics_YMO";
        splitOrders_YMO.Panel1.Controls.Add(gridOrders_YMO);
        GroupBox groupChart_YMO = new() { Name = "groupChart_YMO", Text = "Заказы по статусам", Dock = DockStyle.Fill, Padding = new(8) };
        groupChart_YMO.Controls.Add(panelChart_YMO);
        splitOrders_YMO.Panel2.Controls.Add(groupChart_YMO);
        panelChart_YMO.Paint += PaintChart;
        panelChart_YMO.Resize += (_, _) => panelChart_YMO.Invalidate();
        StatusStrip statusSummary_YMO = new() { Name = "statusSummary_YMO" };
        statusSummary_YMO.Items.Add(labelStatistics_YMO);
        Controls.AddRange([splitOrders_YMO, panelFilters_YMO, toolsOrders_YMO, menuMain_YMO, statusSummary_YMO]);
        FormClosing += (_, e) => e.Cancel = !ConfirmChanges();
        RefreshOrders();
    }

    private RepairOrder? Selected => gridOrders_YMO.CurrentRow?.Tag as RepairOrder;

    private void RefreshOrders()
    {
        RepairStatus? status = comboStatus_YMO.SelectedIndex > 0 ? statuses[comboStatus_YMO.SelectedIndex - 1] : null;
        RepairOrder[] visible = RepairCatalog.Find(orders, textSearch_YMO.Text, status).ToArray();
        DataGridViewColumn? sort = gridOrders_YMO.SortedColumn;
        SortOrder direction = gridOrders_YMO.SortOrder;
        int? selection = Selected?.Id;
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

        foreach (DataGridViewRow row in gridOrders_YMO.Rows)
        {
            if (row.Tag is RepairOrder order && order.Id == selection)
            {
                gridOrders_YMO.CurrentCell = row.Cells[0];
                break;
            }
        }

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
        dirty = true;
        RefreshOrders();
    }

    private void DeleteSelected()
    {
        if (Selected is not RepairOrder order || MessageBox.Show(this, $"Удалить заказ №{order.Id}?",
            "Удаление заказа", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        orders.Remove(order);
        dirty = true;
        RefreshOrders();
    }

    private bool ConfirmChanges()
    {
        if (!dirty)
            return true;
        DialogResult choice = MessageBox.Show(this, "Сохранить изменения журнала?", "Несохранённые изменения",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        return choice == DialogResult.No || (choice == DialogResult.Yes && Save());
    }

    private void Open()
    {
        using OpenFileDialog dialog = new() { Title = "Открыть журнал ремонтов", Filter = "Файлы CSV (*.csv)|*.csv" };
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

    private bool Save(bool saveAs = false)
    {
        string? target = currentPath;
        if (target is null || saveAs)
        {
            using SaveFileDialog dialog = new()
            {
                Title = "Сохранить журнал ремонтов", FileName = target is null ? "Repairs.csv" : Path.GetFileName(target),
                Filter = "Файлы CSV (*.csv)|*.csv", DefaultExt = "csv", OverwritePrompt = true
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

    private void PaintChart(object? sender, PaintEventArgs e)
    {
        int maximum = Math.Max(1, counts.Values.DefaultIfEmpty().Max());
        int width = Math.Max(0, panelChart_YMO.ClientSize.Width - 28);
        for (int i = 0; i < statuses.Length; i++)
        {
            int count = counts.GetValueOrDefault(statuses[i]);
            int y = 16 + 62 * i;
            e.Graphics.DrawString($"{StatusText(statuses[i])}  ·  {count}", Font, SystemBrushes.WindowText, 10, y);
            e.Graphics.FillRectangle(Brushes.Gainsboro, 10, y + 23, width, 16);
            e.Graphics.FillRectangle(Brushes.SteelBlue, 10, y + 23, width * ((float)count / maximum), 16);
        }
    }

    private void ShowGuide() => MessageBox.Show(this,
        "Откройте CSV или добавьте первый заказ. Для редактирования дважды щёлкните строку.\n\n" +
        "Введите текст и выберите статус для фильтрации. Нажмите на заголовок столбца для сортировки. " +
        "Статистика и диаграмма отражают видимые заказы.\n\n" +
        "Команда «Сохранить» записывает весь журнал, включая скрытые фильтром строки.",
        "Краткое руководство", MessageBoxButtons.OK, MessageBoxIcon.Information);

    internal static string StatusText(RepairStatus status) => status switch
    {
        RepairStatus.Planned => "Запланирован",
        RepairStatus.InProgress => "В работе",
        RepairStatus.Completed => "Завершён",
        _ => status.ToString()
    };

    private static ToolStripMenuItem Item(string name, string text, Action action, Keys shortcut = Keys.None)
    {
        ToolStripMenuItem item = new(text) { Name = name, ShortcutKeys = shortcut };
        item.Click += (_, _) => action();
        return item;
    }

    private static ToolStripButton Tool(string name, string text, string hint, Action action)
    {
        ToolStripButton button = new(text) { Name = name, ToolTipText = hint };
        button.Click += (_, _) => action();
        return button;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            toolTips_YMO.Dispose();
        base.Dispose(disposing);
    }
}
