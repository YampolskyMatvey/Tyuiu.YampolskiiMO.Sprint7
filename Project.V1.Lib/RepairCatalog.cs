using System.Globalization;
using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1.Lib;

public static class RepairCatalog
{
    private static readonly CultureInfo CsvCulture = CultureInfo.InvariantCulture;
    private static readonly string[] Header = ["Id", "Date", "Workshop", "Mechanic", "Owner",
        "Plate", "Car", "Work", "Cost", "Status"];

    public static IEnumerable<RepairOrder> Find(IEnumerable<RepairOrder> orders, string query, RepairStatus? status)
    {
        query = query.Trim();
        return orders.Where(order => (!status.HasValue || order.Status == status.Value)
            && new[] { order.Id.ToString(CsvCulture), order.Workshop, order.Mechanic, order.Owner,
                order.Plate, order.Car, order.Work }.Any(field => field.Contains(query, StringComparison.OrdinalIgnoreCase)));
    }

    public static RepairStatistics Summarize(IEnumerable<RepairOrder> orders)
    {
        decimal[] costs = orders.Select(order => order.Cost).ToArray();
        return costs.Length == 0 ? new(0, 0, 0, 0, 0)
            : new(costs.Length, costs.Sum(), costs.Average(), costs.Min(), costs.Max());
    }

    public static IReadOnlyDictionary<RepairStatus, int> CountByStatus(IEnumerable<RepairOrder> orders) =>
        orders.GroupBy(order => order.Status).ToDictionary(group => group.Key, group => group.Count());

    public static List<RepairOrder> Load(string path)
    {
        using TextFieldParser parser = new(path, Encoding.UTF8)
        {
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(";");
        if (parser.EndOfData)
            throw new FormatException("Файл пуст. Ожидается заголовок CSV.");
        if (!Header.SequenceEqual(parser.ReadFields()!))
            throw new FormatException("Заголовок CSV не соответствует журналу ремонтов.");

        List<RepairOrder> orders = [];
        HashSet<int> ids = [];
        while (!parser.EndOfData)
        {
            long line = parser.LineNumber;
            string[] fields;
            try
            {
                fields = parser.ReadFields()!;
            }
            catch (MalformedLineException error)
            {
                throw new FormatException($"Строка {line}: некорректный CSV.", error);
            }

            if (fields.Length != Header.Length
                || !int.TryParse(fields[0], NumberStyles.None, CsvCulture, out int id)
                || id <= 0 || !ids.Add(id)
                || !DateOnly.TryParseExact(fields[1], "yyyy-MM-dd", CsvCulture, DateTimeStyles.None, out DateOnly date)
                || fields[2..8].Any(string.IsNullOrWhiteSpace)
                || !decimal.TryParse(fields[8], NumberStyles.AllowDecimalPoint, CsvCulture, out decimal cost)
                || cost is < 0 or > 1000000000
                || !Enum.TryParse(fields[9], out RepairStatus status) || !Enum.IsDefined(status))
            {
                throw new FormatException($"Строка {line}: неверные данные заказа или повторяющийся номер.");
            }

            orders.Add(new(id, date, fields[2], fields[3], fields[4], fields[5], fields[6], fields[7], cost, status));
        }
        return orders;
    }

    public static void Save(string path, IEnumerable<RepairOrder> orders)
    {
        string target = Path.GetFullPath(path);
        string temporary = Path.Combine(Path.GetDirectoryName(target)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (StreamWriter writer = new(temporary, false, new UTF8Encoding(true)))
            {
                writer.WriteLine(string.Join(';', Header));
                foreach (RepairOrder order in orders)
                {
                    string[] fields = [order.Id.ToString(CsvCulture), order.Date.ToString("yyyy-MM-dd", CsvCulture),
                        order.Workshop, order.Mechanic, order.Owner, order.Plate, order.Car, order.Work,
                        order.Cost.ToString(CsvCulture), order.Status.ToString()];
                    writer.WriteLine(string.Join(';', fields.Select(Escape)));
                }
            }

            File.Move(temporary, target, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static string Escape(string value) =>
        value.IndexOfAny([';', '"', '\r', '\n']) < 0 ? value : "\"" + value.Replace("\"", "\"\"") + "\"";
}
