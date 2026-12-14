namespace Tyuiu.YampolskiiMO.Sprint7.Project.V1;

internal static class Program
{
    // Инициализируем WinForms и запускаем главное окно.
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new FormRepairCatalog_YMO());
    }
}
