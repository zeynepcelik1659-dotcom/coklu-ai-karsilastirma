namespace CokluAI.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ShowError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowError(e.ExceptionObject as Exception);

        if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "providers.json")))
        {
            MessageBox.Show("providers.json dosyası bulunamadı. Bu dosya CokluAI.exe ile aynı klasörde olmalıdır.",
                "Çoklu AI Karşılaştırma", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        Application.Run(new MainForm());
    }

    private static void ShowError(Exception? ex)
    {
        MessageBox.Show("Beklenmeyen bir hata oluştu:\n\n" + (ex?.Message ?? "Bilinmeyen hata"),
            "Çoklu AI Karşılaştırma", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
