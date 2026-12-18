using System.Globalization;
using Tyuiu.YampolskiiMO.Sprint7.Project.V1.Lib;

namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1;

public sealed class FormRepairOrder_YMO : Form
{
    // Родительское окно получает запись после проверки всех полей.
    public RepairOrder? Order { get; private set; }

    public FormRepairOrder_YMO(int id, RepairOrder? order)
    {
        Name = nameof(FormRepairOrder_YMO);
        Text = order is null ? "Новый заказ на ремонт" : $"Редактирование заказа №{id}";
        ClientSize = new(490, 365);
        MinimumSize = new(410, 395);
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Font;

        // Две колонки заменяют отдельные подписи и поля. Статус выбирается из списка.
        DataGridView gridFields_YMO = new()
        {
            Name = "gridFields_YMO", Dock = DockStyle.Fill, RowHeadersVisible = false,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = SystemColors.Window,
            AlternatingRowsDefaultCellStyle = new() { BackColor = Color.AliceBlue }
        };
        gridFields_YMO.Columns.Add(new DataGridViewTextBoxColumn { Name = "columnField_YMO", HeaderText = "Поле", ReadOnly = true });
        gridFields_YMO.Columns.Add("columnValue_YMO", "Значение");
        DataGridViewCell date = Field("Дата (дд.мм.гггг)", (order?.Date ?? DateOnly.FromDateTime(DateTime.Today)).ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
        DataGridViewCell workshop = Field("Мастерская", order?.Workshop);
        DataGridViewCell mechanic = Field("Механик", order?.Mechanic);
        DataGridViewCell owner = Field("Владелец", order?.Owner);
        DataGridViewCell plate = Field("Госномер", order?.Plate);
        DataGridViewCell car = Field("Автомобиль", order?.Car);
        DataGridViewCell work = Field("Вид работ", order?.Work);
        DataGridViewCell cost = Field("Стоимость, ₽", (order?.Cost ?? 0).ToString(CultureInfo.CurrentCulture));
        RepairStatus[] statuses = Enum.GetValues<RepairStatus>();
        string[] labels = statuses.Select(FormRepairCatalog_YMO.StatusText).ToArray();
        int statusRow = gridFields_YMO.Rows.Add("Статус");
        DataGridViewComboBoxCell status = new() { DataSource = labels, Value = FormRepairCatalog_YMO.StatusText(order?.Status ?? RepairStatus.Planned) };
        gridFields_YMO[1, statusRow] = status;
        date.ToolTipText = "Введите дату в формате дд.мм.гггг";
        cost.ToolTipText = "Введите стоимость числом, например 4200,50";
        status.ToolTipText = "Выберите статус из списка";

        // Enter применяет изменения вне поля ввода, Escape отменяет редактирование.
        Button buttonApply_YMO = new() { Name = "buttonApply_YMO", Text = "Применить", AutoSize = true };
        Button buttonCancel_YMO = new() { Name = "buttonCancel_YMO", Text = "Отмена", DialogResult = DialogResult.Cancel };
        FlowLayoutPanel panelActions_YMO = new()
            { Name = "panelActions_YMO", Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        panelActions_YMO.Controls.AddRange([buttonCancel_YMO, buttonApply_YMO]);
        Controls.AddRange([gridFields_YMO, panelActions_YMO]);
        AcceptButton = buttonApply_YMO;
        CancelButton = buttonCancel_YMO;
        gridFields_YMO.CurrentCell = date;

        // Проверяем дату, цену и обязательные значения до формирования записи.
        buttonApply_YMO.Click += (_, _) =>
        {
            if (!gridFields_YMO.EndEdit())
                return;
            DataGridViewCell? missing = new[] { workshop, mechanic, owner, plate, car, work }.FirstOrDefault(cell => Read(cell).Length == 0);
            if (missing is not null)
                Warn(missing, "Заполните все текстовые поля заказа.");
            else if (!DateOnly.TryParseExact(Read(date), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly selectedDate))
                Warn(date, "Введите дату в формате дд.мм.гггг.");
            else if (!decimal.TryParse(Read(cost), out decimal amount) || amount is < 0 or > RepairCatalog.MaximumCost)
                Warn(cost, $"Укажите стоимость от 0 до {RepairCatalog.MaximumCost:N0} ₽.");
            else
            {
                Order = new(id, selectedDate, Read(workshop), Read(mechanic), Read(owner), Read(plate).ToUpperInvariant(),
                    Read(car), Read(work), amount, statuses[Array.IndexOf(labels, Read(status))]);
                DialogResult = DialogResult.OK;
            }
        };

        DataGridViewCell Field(string label, string? value) => gridFields_YMO[1, gridFields_YMO.Rows.Add(label, value)];
        static string Read(DataGridViewCell cell) => cell.Value?.ToString()?.Trim() ?? "";

        void Warn(DataGridViewCell cell, string message)
        {
            MessageBox.Show(this, message, "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            gridFields_YMO.CurrentCell = cell;
            gridFields_YMO.Focus();
        }
    }
}
