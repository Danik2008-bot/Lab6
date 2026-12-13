using Hospital.Services;

namespace Hospital.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // XML-файлы с данными лежат рядом с программой, в папке Data
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");
        var service = new HospitalService(dataFolder);

        Application.Run(new MainForm(service, dataFolder));
    }
}
