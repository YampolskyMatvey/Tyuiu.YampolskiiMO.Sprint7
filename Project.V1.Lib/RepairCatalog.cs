using System.Globalization;
using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1.Lib;

public static class RepairCatalog
{
    public const decimal MaximumCost = 1_000_000_000;

    // Формат CSV одинаков при любом языке Windows.
    private static readonly CultureInfo CsvCulture = CultureInfo.InvariantCulture;
    private const string DateFormat = "yyyy-MM-dd";
    private const string Header = "Id;Date;Workshop;Mechanic;Owner;Plate;Car;Work;Cost;Status";
    private static readonly string[] ColumnNames = Header.Split(';');

    // Сочетаем точный фильтр по статусу и поиск по текстовым полям.
    public static IEnumerable<RepairOrder> Find(IEnumerable<RepairOrder> orders, string query, RepairStatus? status)
    {
        query = query.Trim();
        return orders.Where(order => (!status.HasValue || order.Status == status.Value)
            && new[] { order.Id.ToString(CsvCulture), order.Workshop, order.Mechanic, order.Owner,
                order.Plate, order.Car, order.Work }.Any(field => field.Contains(query, StringComparison.OrdinalIgnoreCase)));
    }

    // Для пустой выборки все показатели равны нулю.
    public static RepairStatistics Summarize(IEnumerable<RepairOrder> orders)
    {
        decimal[] costs = orders.Select(order => order.Cost).ToArray();
        return costs.Length == 0 ? new(0, 0, 0, 0, 0)
            : new(costs.Length, costs.Sum(), costs.Average(), costs.Min(), costs.Max());
    }

    // Группируем заказы по статусам для диаграммы.
    public static IReadOnlyDictionary<RepairStatus, int> CountByStatus(IEnumerable<RepairOrder> orders) =>
        orders.GroupBy(order => order.Status).ToDictionary(group => group.Key, group => group.Count());

    // Читаем CSV с кавычками и валидируем запись перед добавлением в список.
    public static List<RepairOrder> Load(string path)
    {
        using TextFieldParser parser = new(path, Encoding.UTF8) { TrimWhiteSpace = false };
        parser.SetDelimiters(";");
        string[] columns = ReadFields(parser);
        if (columns.Length == 0)
            throw new FormatException("Файл пуст. Ожидается заголовок CSV.");
        if (!ColumnNames.SequenceEqual(columns))
            throw new FormatException("Заголовок CSV не соответствует журналу ремонтов.");

        List<RepairOrder> orders = [];
        HashSet<int> ids = [];
        while (!parser.EndOfData)
        {
            long line = parser.LineNumber;
            string[] fields = ReadFields(parser);
            if (fields.Length != ColumnNames.Length
                || !int.TryParse(fields[0], NumberStyles.None, CsvCulture, out int id)
                || id <= 0 || !ids.Add(id)
                || !DateOnly.TryParseExact(fields[1], DateFormat, CsvCulture, DateTimeStyles.None, out DateOnly date)
                || fields[2..8].Any(string.IsNullOrWhiteSpace)
                || !decimal.TryParse(fields[8], NumberStyles.AllowDecimalPoint, CsvCulture, out decimal cost)
                || cost is < 0 or > MaximumCost
                || !Enum.TryParse(fields[9], out RepairStatus status) || !Enum.IsDefined(status))
            {
                throw new FormatException($"Строка {line}: неверные данные заказа или повторяющийся номер.");
            }

            orders.Add(new(id, date, fields[2], fields[3], fields[4], fields[5], fields[6], fields[7], cost, status));
        }
        return orders;
    }

    // Ошибка кавычек сообщается одинаково и для заголовка, и для данных.
    private static string[] ReadFields(TextFieldParser parser)
    {
        try
        {
            return parser.ReadFields() ?? [];
        }
        catch (MalformedLineException error)
        {
            throw new FormatException($"Строка {error.LineNumber}: некорректный CSV.", error);
        }
    }

    // Сначала полностью записываем временный файл, затем заменяем целевой.
    public static void Save(string path, IEnumerable<RepairOrder> orders)
    {
        string target = Path.GetFullPath(path);
        string temporary = Path.Combine(Path.GetDirectoryName(target)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            var rows = orders.Select(order => string.Join(';', CsvFields(order).Select(Escape)));
            File.WriteAllLines(temporary, rows.Prepend(Header), new UTF8Encoding(true));
            File.Move(temporary, target, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    // Записываем поля в порядке заголовка; дату и деньги форматируем для CSV.
    private static string[] CsvFields(RepairOrder order) =>
        [order.Id.ToString(CsvCulture), order.Date.ToString(DateFormat, CsvCulture),
         order.Workshop, order.Mechanic, order.Owner, order.Plate, order.Car, order.Work,
         order.Cost.ToString(CsvCulture), order.Status.ToString()];

    // Удваиваем кавычки и обрамляем поля со специальными символами.
    private static string Escape(string value) =>
        value.IndexOfAny([';', '"', '\r', '\n']) < 0 ? value : "\"" + value.Replace("\"", "\"\"") + "\"";
}
