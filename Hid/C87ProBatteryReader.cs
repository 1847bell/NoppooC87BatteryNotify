using System.ComponentModel;
using System.Runtime.InteropServices;

namespace NoppooBattery.Hid;

internal static class C87ProBatteryReader
{
    // Windows prepends a report ID byte to the 64-byte HID payload.
    internal const int ReportLength = 65;

    internal static int? ReadPercentage()
    {
        using var handle = NativeMethods.CreateFile(
            HidDeviceLocator.Find(),
            NativeMethods.GenericRead | NativeMethods.GenericWrite,
            NativeMethods.FileShareRead | NativeMethods.FileShareWrite,
            IntPtr.Zero,
            NativeMethods.OpenExisting,
            0,
            IntPtr.Zero);

        if (handle.IsInvalid)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法打开电量查询接口");
        }

        var report = new byte[ReportLength];
        report[1] = 0xF7;
        report[8] = 0xFF - 0xF7;
        if (!NativeMethods.HidD_SetFeature(handle, report, report.Length))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "发送电量查询失败");
        }

        if (!NativeMethods.HidD_GetFeature(handle, report, report.Length))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "读取电量响应失败");
        }

        if (report[4] != 0)
        {
            return null;
        }

        var percentage = report[2];
        return percentage <= 100
            ? percentage
            : throw new InvalidDataException($"电量数值超出范围：{percentage}");
    }
}
