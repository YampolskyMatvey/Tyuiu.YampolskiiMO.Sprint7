namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1.Lib;

public enum RepairStatus { Planned, InProgress, Completed }

public sealed record RepairOrder(int Id, DateOnly Date, string Workshop, string Mechanic,
    string Owner, string Plate, string Car, string Work, decimal Cost, RepairStatus Status);

public sealed record RepairStatistics(int Count, decimal Total, decimal Average, decimal Min, decimal Max);
