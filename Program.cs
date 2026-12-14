namespace NoppooBattery;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        using var mutex = new Mutex(true, @"Local\NoppooBattery", out var isFirstInstance);
        if (!isFirstInstance)
        {
            return;
        }

        Application.Run(new TrayApplicationContext());
    }
}
