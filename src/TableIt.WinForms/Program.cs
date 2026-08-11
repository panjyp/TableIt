using Microsoft.EntityFrameworkCore;
using TableIt.Data;

namespace TableIt.WinForms;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();

        var splash = new SplashForm();
        splash.Show();
        splash.Refresh();

        var appDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TableIt2");
        Directory.CreateDirectory(appDataDir);
        var dbPath = Path.Combine(appDataDir, "tableit.db");

        var options = new DbContextOptionsBuilder<TableItDbContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;
        using var db = new TableItDbContext(options);
        db.Database.Migrate();

        var mainForm = new MainForm(options);
        mainForm.Shown += (_, _) => splash.Close();

        Application.Run(mainForm);
    }
}