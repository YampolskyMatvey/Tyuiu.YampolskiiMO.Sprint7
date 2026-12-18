using System.ComponentModel;
using Tyuiu.YampolskiiMO.Sprint7.Project.V1.Lib;

namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1;

public sealed partial class FormRepairCatalog_YMO : Form
{
    // Полный журнал, путь к CSV и признак несохранённых изменений.
    private static readonly RepairStatus[] Statuses = Enum.GetValues<RepairStatus>();
    private IReadOnlyDictionary<RepairStatus, int> counts = RepairCatalog.CountByStatus([]);
    private List<RepairOrder> orders = [];
    private string? currentPath;
    private bool dirty;
    private enum CsvAction { Open, Save, SaveAs }

    public FormRepairCatalog_YMO()
    {
        InitializeLayout();
        FormClosing += (_, e) => e.Cancel = !ConfirmChanges();
        RefreshOrders();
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

    private void UpdateTitle() =>
        Text = $"Авторемонтные мастерские — {Path.GetFileName(currentPath) ?? "Новый журнал"}{(dirty ? " *" : "")}";

}
