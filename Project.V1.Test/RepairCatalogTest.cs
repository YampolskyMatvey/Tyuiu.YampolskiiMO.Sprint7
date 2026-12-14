using Tyuiu.YampolskiiMO.Sprint7.Project.V1.Lib;

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1.Test;

[TestClass]
public sealed class RepairCatalogTest
{
    private static readonly RepairOrder First = new(1, new(2026, 12, 14), "Мастерская «Север»", "Механик А.",
        "Владелец А.", "А123БВ72", "Лада", "Замена масла; фильтр \"А\"", 3650.75m, RepairStatus.Completed);

    [TestMethod]
    public void Find_CombinesSearchAndStatus()
    {
        RepairOrder second = First with { Id = 2, Status = RepairStatus.Planned };
        Assert.AreEqual(First, RepairCatalog.Find([First, second], "а123", RepairStatus.Completed).Single());
        Assert.IsEmpty(RepairCatalog.Find([First, second], "неизвестный", null));
    }

    [TestMethod]
    public void Summarize_ComputesAllValues()
    {
        RepairOrder second = First with { Id = 2, Cost = 1349.25m };
        Assert.AreEqual(new RepairStatistics(2, 5000m, 2500m, 1349.25m, 3650.75m), RepairCatalog.Summarize([First, second]));
        Assert.AreEqual(new RepairStatistics(0, 0, 0, 0, 0), RepairCatalog.Summarize([]));
        Assert.AreEqual(2, RepairCatalog.CountByStatus([First, second])[RepairStatus.Completed]);
    }

    // Проверяем чтение сложного поля и замену содержимого файла.
    [TestMethod]
    public void Csv_RoundTripsQuotedFieldsAndOverwrites() => WithTempFile(path =>
    {
        RepairCatalog.Save(path, [First]);
        Assert.AreEqual(First, RepairCatalog.Load(path).Single());
        RepairCatalog.Save(path, []);
        Assert.IsEmpty(RepairCatalog.Load(path));
    });

    // Два одинаковых номера делают журнал некорректным.
    [TestMethod]
    public void Csv_RejectsDuplicateIds() => WithTempFile(path =>
    {
        RepairCatalog.Save(path, [First, First]);
        Assert.ThrowsExactly<FormatException>(() => RepairCatalog.Load(path));
    });

    // У каждого теста свой временный файл, который удаляется даже при ошибке.
    private static void WithTempFile(Action<string> test)
    {
        string path = Path.GetTempFileName();
        try { test(path); }
        finally { File.Delete(path); }
    }
}
