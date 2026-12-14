using Tyuiu.YampolskiiMO.Sprint7.Project.V1.Lib;

namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1;

public sealed class FormRepairOrder_YMO : Form
{
    // Родительское окно получает заказ только после успешной проверки.
    public RepairOrder? Order { get; private set; }

    public FormRepairOrder_YMO(int id, RepairOrder? order)
    {
        Name = nameof(FormRepairOrder_YMO);
        Text = order is null ? "Новый заказ на ремонт" : $"Редактирование заказа №{id}";
        ClientSize = new(490, 365);
        MinimumSize = new(410, 395);
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Font;
        MaximizeBox = MinimizeBox = false;
        // Каждая строка таблицы содержит подпись и поле. При редактировании поля сразу заполняются.
        TableLayoutPanel tableFields_YMO = new()
        {
            Name = "tableFields_YMO", Dock = DockStyle.Fill, ColumnCount = 2,
            Padding = new(12), AutoScroll = true
        };
        tableFields_YMO.ColumnStyles.Add(new(SizeType.Absolute, 115));
        tableFields_YMO.ColumnStyles.Add(new(SizeType.Percent, 100));

        DateTimePicker pickerDate_YMO = new() { Format = DateTimePickerFormat.Short };
        // Если дата из CSV выходит за границы календаря, сохраняем её до ручной правки.
        DateTime date = order?.Date.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
        pickerDate_YMO.Value = date < pickerDate_YMO.MinDate ? pickerDate_YMO.MinDate
            : date > pickerDate_YMO.MaxDate ? pickerDate_YMO.MaxDate : date;
        DateTime initialPickerDate = pickerDate_YMO.Value;
        AddField("Date", "Дата", pickerDate_YMO);
        TextBox textWorkshop_YMO = TextField("Workshop", "Мастерская", order?.Workshop);
        TextBox textMechanic_YMO = TextField("Mechanic", "Механик", order?.Mechanic);
        TextBox textOwner_YMO = TextField("Owner", "Владелец", order?.Owner);
        TextBox textPlate_YMO = TextField("Plate", "Госномер", order?.Plate);
        TextBox textCar_YMO = TextField("Car", "Автомобиль", order?.Car);
        TextBox textWork_YMO = TextField("Work", "Вид работ", order?.Work);
        NumericUpDown numberCost_YMO = new()
            { DecimalPlaces = 2, Maximum = RepairCatalog.MaximumCost, ThousandsSeparator = true, Value = order?.Cost ?? 0 };
        AddField("Cost", "Стоимость, ₽", numberCost_YMO);
        RepairStatus[] statuses = Enum.GetValues<RepairStatus>();
        ComboBox comboStatus_YMO = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        comboStatus_YMO.Items.AddRange(statuses.Select(FormRepairCatalog_YMO.StatusText).ToArray());
        comboStatus_YMO.SelectedIndex = order is null ? 0 : Array.IndexOf(statuses, order.Status);
        AddField("Status", "Статус", comboStatus_YMO);
        // Enter применяет изменения, Escape закрывает окно без сохранения.
        Button buttonApply_YMO = new() { Name = "buttonApply_YMO", Text = "Применить", AutoSize = true };
        Button buttonCancel_YMO = new() { Name = "buttonCancel_YMO", Text = "Отмена", AutoSize = true, DialogResult = DialogResult.Cancel };
        FlowLayoutPanel panelActions_YMO = new()
        {
            Name = "panelActions_YMO", Dock = DockStyle.Bottom, Height = 45,
            Padding = new(6), FlowDirection = FlowDirection.RightToLeft
        };
        panelActions_YMO.Controls.AddRange([buttonCancel_YMO, buttonApply_YMO]);
        Controls.AddRange([tableFields_YMO, panelActions_YMO]);
        AcceptButton = buttonApply_YMO;
        CancelButton = buttonCancel_YMO;
        buttonApply_YMO.Click += (_, _) => Apply();
        // Для каждого поля используем одну настройку имени и размещения.
        void AddField(string name, string caption, Control field)
        {
            field.Name = $"field{name}_YMO";
            field.Dock = DockStyle.Fill;
            int row = tableFields_YMO.RowCount++;
            tableFields_YMO.RowStyles.Add(new(SizeType.AutoSize));
            tableFields_YMO.Controls.Add(new Label
                { Name = $"label{name}_YMO", Text = caption, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
            tableFields_YMO.Controls.Add(field, 1, row);
        }

        TextBox TextField(string name, string caption, string? value)
        {
            TextBox field = new() { Text = value ?? "" };
            AddField(name, caption, field);
            return field;
        }
        // Проверяем обязательные поля и возвращаем новую запись с тем же номером.
        void Apply()
        {
            TextBox[] required = [textWorkshop_YMO, textMechanic_YMO, textOwner_YMO, textPlate_YMO, textCar_YMO, textWork_YMO];
            var empty = required.FirstOrDefault(field => string.IsNullOrWhiteSpace(field.Text));
            if (empty is not null)
            {
                MessageBox.Show(this, "Заполните все текстовые поля заказа.", "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                empty.Focus();
                return;
            }

            DateOnly selectedDate = order is not null && pickerDate_YMO.Value == initialPickerDate
                ? order.Date : DateOnly.FromDateTime(pickerDate_YMO.Value);
            Order = new(id, selectedDate, textWorkshop_YMO.Text.Trim(), textMechanic_YMO.Text.Trim(),
                textOwner_YMO.Text.Trim(), textPlate_YMO.Text.Trim().ToUpperInvariant(), textCar_YMO.Text.Trim(),
                textWork_YMO.Text.Trim(), numberCost_YMO.Value, statuses[comboStatus_YMO.SelectedIndex]);
            DialogResult = DialogResult.OK;
        }
    }
}
