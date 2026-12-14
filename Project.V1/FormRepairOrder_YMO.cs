using Tyuiu.YampolskiiMO.Sprint7.Project.V1.Lib;

namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1;

public sealed class FormRepairOrder_YMO : Form
{
    private readonly DateTimePicker pickerDate_YMO = new() { Name = "pickerDate_YMO", Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill };
    private readonly TextBox textWorkshop_YMO = Field("textWorkshop_YMO");
    private readonly TextBox textMechanic_YMO = Field("textMechanic_YMO");
    private readonly TextBox textOwner_YMO = Field("textOwner_YMO");
    private readonly TextBox textPlate_YMO = Field("textPlate_YMO");
    private readonly TextBox textCar_YMO = Field("textCar_YMO");
    private readonly TextBox textWork_YMO = Field("textWork_YMO");
    private readonly NumericUpDown numberCost_YMO = new()
    {
        Name = "numberCost_YMO", DecimalPlaces = 2, Maximum = 1000000000, ThousandsSeparator = true, Dock = DockStyle.Fill
    };
    private readonly ComboBox comboStatus_YMO = new()
    {
        Name = "comboStatus_YMO", DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill
    };
    private readonly RepairStatus[] statuses = Enum.GetValues<RepairStatus>();

    public RepairOrder? Order { get; private set; }

    public FormRepairOrder_YMO(int id, RepairOrder? order)
    {
        Name = nameof(FormRepairOrder_YMO);
        Text = order is null ? "Новый заказ на ремонт" : $"Редактирование заказа №{id}";
        ClientSize = new(490, 365);
        MinimumSize = new(410, 395);
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Font;
        MaximizeBox = false;
        MinimizeBox = false;

        TableLayoutPanel tableFields_YMO = new()
        {
            Name = "tableFields_YMO", Dock = DockStyle.Fill, ColumnCount = 2,
            RowCount = 9, Padding = new(12), AutoScroll = true
        };
        tableFields_YMO.ColumnStyles.Add(new(SizeType.Absolute, 115));
        tableFields_YMO.ColumnStyles.Add(new(SizeType.Percent, 100));
        (string Name, string Caption, Control Field)[] fields =
        [
            ("Date", "Дата", pickerDate_YMO), ("Workshop", "Мастерская", textWorkshop_YMO),
            ("Mechanic", "Механик", textMechanic_YMO), ("Owner", "Владелец", textOwner_YMO),
            ("Plate", "Госномер", textPlate_YMO), ("Car", "Автомобиль", textCar_YMO),
            ("Work", "Вид работ", textWork_YMO), ("Cost", "Стоимость, ₽", numberCost_YMO),
            ("Status", "Статус", comboStatus_YMO)
        ];

        for (int i = 0; i < fields.Length; i++)
        {
            var field = fields[i];
            tableFields_YMO.RowStyles.Add(new(SizeType.AutoSize));
            tableFields_YMO.Controls.Add(new Label
                { Name = $"label{field.Name}_YMO", Text = field.Caption, AutoSize = true, Anchor = AnchorStyles.Left }, 0, i);
            tableFields_YMO.Controls.Add(field.Field, 1, i);
        }

        comboStatus_YMO.Items.AddRange(statuses.Select(FormRepairCatalog_YMO.StatusText).Cast<object>().ToArray());
        comboStatus_YMO.SelectedIndex = 0;
        if (order is not null)
        {
            pickerDate_YMO.Value = order.Date.ToDateTime(TimeOnly.MinValue);
            textWorkshop_YMO.Text = order.Workshop;
            textMechanic_YMO.Text = order.Mechanic;
            textOwner_YMO.Text = order.Owner;
            textPlate_YMO.Text = order.Plate;
            textCar_YMO.Text = order.Car;
            textWork_YMO.Text = order.Work;
            numberCost_YMO.Value = order.Cost;
            comboStatus_YMO.SelectedIndex = Array.IndexOf(statuses, order.Status);
        }

        Button buttonApply_YMO = new() { Name = "buttonApply_YMO", Text = "Применить", AutoSize = true };
        Button buttonCancel_YMO = new() { Name = "buttonCancel_YMO", Text = "Отмена", AutoSize = true, DialogResult = DialogResult.Cancel };
        FlowLayoutPanel panelActions_YMO = new()
        {
            Name = "panelActions_YMO", Dock = DockStyle.Bottom, Height = 45,
            Padding = new(6), FlowDirection = FlowDirection.RightToLeft
        };
        panelActions_YMO.Controls.AddRange([buttonCancel_YMO, buttonApply_YMO]);
        Controls.AddRange([tableFields_YMO, panelActions_YMO]);
        buttonApply_YMO.Click += (_, _) => Apply(id);
        AcceptButton = buttonApply_YMO;
        CancelButton = buttonCancel_YMO;
    }

    private void Apply(int id)
    {
        TextBox[] required = [textWorkshop_YMO, textMechanic_YMO, textOwner_YMO, textPlate_YMO, textCar_YMO, textWork_YMO];
        TextBox? empty = required.FirstOrDefault(field => string.IsNullOrWhiteSpace(field.Text));
        if (empty is not null)
        {
            MessageBox.Show(this, "Заполните все текстовые поля заказа.", "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            empty.Focus();
            return;
        }

        Order = new(id, DateOnly.FromDateTime(pickerDate_YMO.Value), textWorkshop_YMO.Text.Trim(),
            textMechanic_YMO.Text.Trim(), textOwner_YMO.Text.Trim(), textPlate_YMO.Text.Trim().ToUpperInvariant(),
            textCar_YMO.Text.Trim(), textWork_YMO.Text.Trim(), numberCost_YMO.Value, statuses[comboStatus_YMO.SelectedIndex]);
        DialogResult = DialogResult.OK;
    }

    private static TextBox Field(string name) => new() { Name = name, Dock = DockStyle.Fill };
}
