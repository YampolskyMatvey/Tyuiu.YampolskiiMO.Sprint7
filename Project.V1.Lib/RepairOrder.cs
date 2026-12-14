namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1.Lib;

// Допустимые статусы ремонта.
public enum RepairStatus { Planned, InProgress, Completed }

// Одна запись журнала и соответствующая строка CSV.
public sealed record RepairOrder(int Id, DateOnly Date, string Workshop, string Mechanic,
    string Owner, string Plate, string Car, string Work, decimal Cost, RepairStatus Status);

// Показатели по текущей выборке заказов.
public sealed record RepairStatistics(int Count, decimal Total, decimal Average, decimal Min, decimal Max);
