namespace NoppooBattery;

internal sealed class IntervalDialog : Form
{
    private readonly NumericUpDown _minutesInput;

    internal IntervalDialog(int currentMinutes)
    {
        Text = "刷新间隔";
        ClientSize = new Size(292, 122);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Dpi;

        var prompt = new Label
        {
            AutoSize = true,
            Location = new Point(24, 27),
            Text = "每隔"
        };

        _minutesInput = new NumericUpDown
        {
            Location = new Point(70, 23),
            Size = new Size(120, 27),
            Minimum = 1,
            Maximum = 1440,
            Value = Math.Clamp(currentMinutes, 1, 1440)
        };

        var unit = new Label
        {
            AutoSize = true,
            Location = new Point(199, 27),
            Text = "分钟"
        };

        var okButton = new Button
        {
            DialogResult = DialogResult.OK,
            Location = new Point(116, 76),
            Size = new Size(72, 30),
            Text = "确定"
        };

        var cancelButton = new Button
        {
            DialogResult = DialogResult.Cancel,
            Location = new Point(196, 76),
            Size = new Size(72, 30),
            Text = "取消"
        };

        AcceptButton = okButton;
        CancelButton = cancelButton;
        Controls.AddRange([prompt, _minutesInput, unit, okButton, cancelButton]);
    }

    internal int RefreshMinutes => (int)_minutesInput.Value;
}
