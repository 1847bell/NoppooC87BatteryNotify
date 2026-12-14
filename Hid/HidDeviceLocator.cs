using System.ComponentModel;
using System.Runtime.InteropServices;

namespace NoppooBattery.Hid;

internal sealed class HidDeviceNotFoundException : Exception
{
    internal HidDeviceNotFoundException()
        : base("未检测到 NOPPOO 2.4G 接收器的电量接口")
    {
    }
}

internal static class HidDeviceLocator
{
    private const ushort VendorId = 0x3151;
    private const ushort WirelessProductId = 0x4011;
    private static readonly IntPtr InvalidHandleValue = new(-1);

    internal static string Find()
    {
        NativeMethods.HidD_GetHidGuid(out var hidGuid);
        var deviceInfoSet = NativeMethods.SetupDiGetClassDevs(
            ref hidGuid,
            IntPtr.Zero,
            IntPtr.Zero,
            NativeMethods.DigcfPresent | NativeMethods.DigcfDeviceInterface);

        if (deviceInfoSet == InvalidHandleValue)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        try
        {
            for (uint index = 0; ; index++)
            {
                var interfaceData = new NativeMethods.SpDeviceInterfaceData
                {
                    Size = (uint)Marshal.SizeOf<NativeMethods.SpDeviceInterfaceData>()
                };

                if (!NativeMethods.SetupDiEnumDeviceInterfaces(
                        deviceInfoSet,
                        IntPtr.Zero,
                        ref hidGuid,
                        index,
                        ref interfaceData))
                {
                    var error = Marshal.GetLastWin32Error();
                    if (error == NativeMethods.ErrorNoMoreItems)
                    {
                        break;
                    }

                    throw new Win32Exception(error);
                }

                var path = GetDevicePath(deviceInfoSet, ref interfaceData);
                using var handle = NativeMethods.CreateFile(
                    path,
                    0,
                    NativeMethods.FileShareRead | NativeMethods.FileShareWrite,
                    IntPtr.Zero,
                    NativeMethods.OpenExisting,
                    0,
                    IntPtr.Zero);

                if (handle.IsInvalid || !IsTargetDevice(handle))
                {
                    continue;
                }

                var capabilities = GetCapabilities(handle);
                if (capabilities.UsagePage == 0xFFFF && capabilities.Usage is 1 or 2
                    && capabilities.FeatureReportByteLength == C87ProBatteryReader.ReportLength)
                {
                    return path;
                }
            }
        }
        finally
        {
            NativeMethods.SetupDiDestroyDeviceInfoList(deviceInfoSet);
        }

        throw new HidDeviceNotFoundException();
    }

    private static string GetDevicePath(
        IntPtr deviceInfoSet,
        ref NativeMethods.SpDeviceInterfaceData interfaceData)
    {
        NativeMethods.SetupDiGetDeviceInterfaceDetail(
            deviceInfoSet,
            ref interfaceData,
            IntPtr.Zero,
            0,
            out var requiredSize,
            IntPtr.Zero);

        var detailBuffer = Marshal.AllocHGlobal((int)requiredSize);
        try
        {
            Marshal.WriteInt32(detailBuffer, IntPtr.Size == 8 ? 8 : 6);
            if (!NativeMethods.SetupDiGetDeviceInterfaceDetail(
                    deviceInfoSet,
                    ref interfaceData,
                    detailBuffer,
                    requiredSize,
                    out _,
                    IntPtr.Zero))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            return Marshal.PtrToStringUni(IntPtr.Add(detailBuffer, 4))
                ?? throw new InvalidOperationException("无法读取 HID 设备路径");
        }
        finally
        {
            Marshal.FreeHGlobal(detailBuffer);
        }
    }

    private static bool IsTargetDevice(
        Microsoft.Win32.SafeHandles.SafeFileHandle handle)
    {
        var attributes = new NativeMethods.HiddAttributes
        {
            Size = (uint)Marshal.SizeOf<NativeMethods.HiddAttributes>()
        };

        return NativeMethods.HidD_GetAttributes(handle, ref attributes)
            && attributes.VendorId == VendorId
            && attributes.ProductId == WirelessProductId;
    }

    private static NativeMethods.HidpCaps GetCapabilities(
        Microsoft.Win32.SafeHandles.SafeFileHandle handle)
    {
        if (!NativeMethods.HidD_GetPreparsedData(handle, out var preparsedData))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        try
        {
            var capabilities = new NativeMethods.HidpCaps
            {
                Reserved = new ushort[17]
            };

            var status = NativeMethods.HidP_GetCaps(preparsedData, ref capabilities);
            if (status != NativeMethods.HidpStatusSuccess)
            {
                throw new InvalidOperationException($"HidP_GetCaps 失败：0x{status:X8}");
            }

            return capabilities;
        }
        finally
        {
            NativeMethods.HidD_FreePreparsedData(preparsedData);
        }
    }
}
