using NoppooBattery.Hid;

namespace NoppooBattery;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private static readonly int[] PresetIntervals = [1, 5, 10, 30, 60];

    // 单次刷新读取失败后等待 3 秒重试，最多尝试 3 次（首次 + 2 次重试），全部失败才提示错误并清零
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(3);
    private const int MaxReadAttempts = 3;

    private readonly SettingsStore _settingsStore = new();
    private readonly AppSettings _settings;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _statusItem;
    private readonly ToolStripMenuItem _refreshItem;
    private readonly ToolStripMenuItem _intervalMenu;
    private readonly ToolStripMenuItem _displayModeMenu;
    private readonly ToolStripMenuItem _startupItem;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly CancellationTokenSource _shutdown = new();

    private Icon? _currentIcon;
    private int? _lastPercentage;
    private bool _refreshing;
    private string? _lastError;

    internal TrayApplicationContext()
    {
        _settings = _settingsStore.Load();
        _statusItem = new ToolStripMenuItem("正在读取电量...") { Enabled = false };
        _refreshItem = new ToolStripMenuItem("立即刷新");
        _refreshItem.Click += async (_, _) => await RefreshBatteryAsync();

        _intervalMenu = new ToolStripMenuItem("刷新间隔");
        BuildIntervalMenu();

        _displayModeMenu = new ToolStripMenuItem("切换显示");
        BuildDisplayModeMenu();

        _startupItem = new ToolStripMenuItem("开机启动")
        {
            Checked = StartupManager.IsEnabled()
        };
        _startupItem.Click += (_, _) => ToggleStartup();

        var exitItem = new ToolStripMenuItem("退出");
        exitItem.Click += (_, _) => ExitThread();

        _menu = new ContextMenuStrip();
        _menu.Items.AddRange([
            _statusItem,
            new ToolStripSeparator(),
            _refreshItem,
            _intervalMenu,
            _displayModeMenu,
            _startupItem,
            new ToolStripSeparator(),
            exitItem
        ]);

        _currentIcon = TrayIconRenderer.Create(null, displayMode: _settings.DisplayMode);
        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = _menu,
            Icon = _currentIcon,
            Text = "NOPPOO C87Pro 电量：正在读取",
            Visible = true
        };
        _notifyIcon.DoubleClick += async (_, _) => await RefreshBatteryAsync();

        _timer = new System.Windows.Forms.Timer();
        _timer.Tick += async (_, _) => await RefreshBatteryAsync();
        ApplyInterval();

        _ = RefreshBatteryAsync();
    }

    protected override void ExitThreadCore()
    {
        _shutdown.Cancel();
        _timer.Stop();
        _timer.Dispose();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _currentIcon?.Dispose();
        _menu.Dispose();
        _shutdown.Dispose();
        base.ExitThreadCore();
    }

    private async Task RefreshBatteryAsync()
    {
        if (_refreshing)
        {
            return;
        }

        _refreshing = true;
        _refreshItem.Enabled = false;
        try
        {
            var lastErrorMessage = "读取电量失败";
            for (var attempt = 1; attempt <= MaxReadAttempts; attempt++)
            {
                try
                {
                    var percentage = await Task.Run(C87ProBatteryReader.ReadPercentage, _shutdown.Token);
                    if (_shutdown.IsCancellationRequested)
                    {
                        return;
                    }

                    UpdateBattery(percentage);
                    _lastError = null;
                    return;
                }
                catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception exception)
                {
                    lastErrorMessage = exception.Message;
                }

                if (attempt < MaxReadAttempts)
                {
                    await Task.Delay(RetryDelay, _shutdown.Token);
                }
            }

            UpdateError(lastErrorMessage);
        }
        catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            UpdateError(exception.Message);
        }
        finally
        {
            _refreshing = false;
            if (!_shutdown.IsCancellationRequested)
            {
                _refreshItem.Enabled = true;
            }
        }
    }

    private void UpdateBattery(int? percentage)
    {
        _lastPercentage = percentage;
        RedrawCurrentIcon();
        var status = percentage is int value ? $"{value}%" : "键盘离线";
        _statusItem.Text = $"电量：{status}";
        _notifyIcon.Text = $"NOPPOO C87Pro 电量：{status}";
    }

    private void UpdateError(string message)
    {
        _lastPercentage = null;
        RedrawCurrentIcon();
        _statusItem.Text = "电量：读取失败";
        _notifyIcon.Text = "NOPPOO C87Pro 电量：读取失败";

        if (!string.Equals(_lastError, message, StringComparison.Ordinal))
        {
            _notifyIcon.ShowBalloonTip(3000, "NOPPOO C87Pro 电量", message, ToolTipIcon.Warning);
            _lastError = message;
        }
    }

    private void ReplaceIcon(Icon icon)
    {
        var previousIcon = _currentIcon;
        _currentIcon = icon;
        _notifyIcon.Icon = icon;
        previousIcon?.Dispose();
    }

    private void RedrawCurrentIcon()
    {
        ReplaceIcon(TrayIconRenderer.Create(_lastPercentage, displayMode: _settings.DisplayMode));
    }

    private void BuildDisplayModeMenu()
    {
        var numberItem = new ToolStripMenuItem("数字") { Tag = TrayDisplayMode.NumberOnly };
        numberItem.Click += (_, _) => SetDisplayMode(TrayDisplayMode.NumberOnly);
        _displayModeMenu.DropDownItems.Add(numberItem);

        var iconAndNumberItem = new ToolStripMenuItem("图标+数字") { Tag = TrayDisplayMode.IconAndNumber };
        iconAndNumberItem.Click += (_, _) => SetDisplayMode(TrayDisplayMode.IconAndNumber);
        _displayModeMenu.DropDownItems.Add(iconAndNumberItem);
        UpdateDisplayModeChecks();
    }

    private void SetDisplayMode(TrayDisplayMode displayMode)
    {
        if (_settings.DisplayMode == displayMode)
        {
            return;
        }

        var previousMode = _settings.DisplayMode;
        _settings.DisplayMode = displayMode;
        try
        {
            _settingsStore.Save(_settings);
            UpdateDisplayModeChecks();
            RedrawCurrentIcon();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _settings.DisplayMode = previousMode;
            _notifyIcon.ShowBalloonTip(3000, "保存设置失败", exception.Message, ToolTipIcon.Error);
        }
    }

    private void UpdateDisplayModeChecks()
    {
        foreach (ToolStripItem item in _displayModeMenu.DropDownItems)
        {
            if (item is ToolStripMenuItem menuItem && menuItem.Tag is TrayDisplayMode displayMode)
            {
                menuItem.Checked = displayMode == _settings.DisplayMode;
            }
        }
    }

    private void BuildIntervalMenu()
    {
        foreach (var minutes in PresetIntervals)
        {
            var item = new ToolStripMenuItem($"{minutes} 分钟")
            {
                Tag = minutes
            };
            item.Click += (_, _) => SetInterval(minutes);
            _intervalMenu.DropDownItems.Add(item);
        }

        _intervalMenu.DropDownItems.Add(new ToolStripSeparator());
        var customItem = new ToolStripMenuItem("自定义...");
        customItem.Click += (_, _) => SetCustomInterval();
        _intervalMenu.DropDownItems.Add(customItem);
        UpdateIntervalChecks();
    }

    private void SetCustomInterval()
    {
        using var dialog = new IntervalDialog(_settings.RefreshMinutes);
        if (dialog.ShowDialog() == DialogResult.OK)
        {
            SetInterval(dialog.RefreshMinutes);
        }
    }

    private void SetInterval(int minutes)
    {
        var previousMinutes = _settings.RefreshMinutes;
        _settings.RefreshMinutes = Math.Clamp(minutes, 1, 1440);
        try
        {
            _settingsStore.Save(_settings);
            ApplyInterval();
            UpdateIntervalChecks();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _settings.RefreshMinutes = previousMinutes;
            _notifyIcon.ShowBalloonTip(3000, "保存设置失败", exception.Message, ToolTipIcon.Error);
        }
    }

    private void ApplyInterval()
    {
        _timer.Interval = checked(_settings.RefreshMinutes * 60 * 1000);
        _timer.Start();
        _intervalMenu.Text = $"刷新间隔：{_settings.RefreshMinutes} 分钟";
    }

    private void UpdateIntervalChecks()
    {
        foreach (ToolStripItem item in _intervalMenu.DropDownItems)
        {
            if (item is ToolStripMenuItem menuItem && menuItem.Tag is int minutes)
            {
                menuItem.Checked = minutes == _settings.RefreshMinutes;
            }
        }
    }

    private void ToggleStartup()
    {
        var enabled = !_startupItem.Checked;
        try
        {
            StartupManager.SetEnabled(enabled);
            _startupItem.Checked = StartupManager.IsEnabled();
        }
        catch (Exception exception) when (
            exception is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            _notifyIcon.ShowBalloonTip(3000, "开机启动设置失败", exception.Message, ToolTipIcon.Error);
        }
    }
}
