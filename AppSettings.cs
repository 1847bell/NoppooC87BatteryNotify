namespace NoppooBattery;

internal enum TrayDisplayMode
{
    IconAndNumber,
    NumberOnly
}

internal sealed class AppSettings
{
    internal const int DefaultRefreshMinutes = 10;

    public int RefreshMinutes { get; set; } = DefaultRefreshMinutes;
    public TrayDisplayMode DisplayMode { get; set; } = TrayDisplayMode.IconAndNumber;
}
