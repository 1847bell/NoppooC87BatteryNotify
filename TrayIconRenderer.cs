using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace NoppooBattery;

internal static class TrayIconRenderer
{
    internal static Icon Create(
        int? percentage,
        bool isCharging = false,
        TrayDisplayMode displayMode = TrayDisplayMode.IconAndNumber)
    {
        using var bitmap = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        graphics.Clear(Color.Transparent);

        var fillColor = isCharging ? Color.FromArgb(38, 124, 181) : percentage switch
        {
            null => Color.FromArgb(105, 112, 122),
            <= 20 => Color.FromArgb(207, 65, 65),
            <= 50 => Color.FromArgb(205, 145, 32),
            _ => Color.FromArgb(39, 142, 84)
        };

        var text = percentage?.ToString() ?? "--";
        if (displayMode == TrayDisplayMode.NumberOnly)
        {
            DrawNumberOnly(graphics, text);
        }
        else
        {
            DrawIconAndNumber(graphics, text, fillColor, isCharging);
        }

        var iconHandle = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(iconHandle);
            return (Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(iconHandle);
        }
    }

    private static void DrawNumberOnly(Graphics graphics, string text)
    {
        using var fontFamily = new FontFamily("Segoe UI");
        using var textPath = new GraphicsPath();
        textPath.AddString(
            text,
            fontFamily,
            (int)FontStyle.Regular,
            32f,
            PointF.Empty,
            StringFormat.GenericTypographic);

        var bounds = textPath.GetBounds();
        var scale = Math.Min(30f / bounds.Width, 26f / bounds.Height);
        using var transform = new Matrix();
        transform.Translate(-bounds.X, -bounds.Y);
        textPath.Transform(transform);
        transform.Reset();
        transform.Scale(scale, scale);
        textPath.Transform(transform);
        bounds = textPath.GetBounds();
        transform.Reset();
        transform.Translate((32f - bounds.Width) / 2f, (32f - bounds.Height) / 2f);
        textPath.Transform(transform);

        var usesLightTheme = Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "SystemUsesLightTheme",
            0) is int value && value != 0;
        var textColor = usesLightTheme ? Color.Black : Color.White;
        var outlineColor = usesLightTheme ? Color.White : Color.Black;
        using var textBrush = new SolidBrush(textColor);
        using var outlinePen = new Pen(outlineColor, 1f)
        {
            LineJoin = LineJoin.Round
        };

        graphics.DrawPath(outlinePen, textPath);
        graphics.FillPath(textBrush, textPath);
    }

    private static void DrawIconAndNumber(Graphics graphics, string text, Color fillColor, bool isCharging)
    {
        using var fillBrush = new SolidBrush(fillColor);
        using var outlinePen = new Pen(Color.FromArgb(245, 245, 245), 2);
        graphics.FillRectangle(fillBrush, 2, 5, 27, 22);
        graphics.DrawRectangle(outlinePen, 2, 5, 27, 22);
        graphics.FillRectangle(Brushes.WhiteSmoke, 29, 11, 3, 10);

        using var fontFamily = new FontFamily("Segoe UI");
        using var textPath = new GraphicsPath();
        textPath.AddString(
            text,
            fontFamily,
            (int)FontStyle.Bold,
            32f,
            PointF.Empty,
            StringFormat.GenericTypographic);

        var textArea = isCharging
            ? new RectangleF(4, 7, 19, 18)
            : new RectangleF(4, 7, 24, 18);
        var bounds = textPath.GetBounds();
        var scale = Math.Min(textArea.Width / bounds.Width, textArea.Height / bounds.Height);
        using var transform = new Matrix();
        transform.Translate(-bounds.X, -bounds.Y);
        textPath.Transform(transform);
        transform.Reset();
        transform.Scale(scale, scale);
        textPath.Transform(transform);
        bounds = textPath.GetBounds();
        transform.Reset();
        transform.Translate(
            textArea.X + ((textArea.Width - bounds.Width) / 2f),
            textArea.Y + ((textArea.Height - bounds.Height) / 2f));
        textPath.Transform(transform);

        using var textBrush = new SolidBrush(Color.White);
        using var textOutlinePen = new Pen(Color.FromArgb(150, 0, 0, 0), 1f)
        {
            LineJoin = LineJoin.Round
        };
        graphics.DrawPath(textOutlinePen, textPath);
        graphics.FillPath(textBrush, textPath);

        if (isCharging)
        {
            Point[] lightning =
            [
                new(27, 1),
                new(22, 10),
                new(26, 10),
                new(23, 18),
                new(31, 8),
                new(28, 8)
            ];
            graphics.FillPolygon(Brushes.Gold, lightning);
        }
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr iconHandle);
}
