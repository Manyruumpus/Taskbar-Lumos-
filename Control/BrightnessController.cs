using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Management.Infrastructure;

namespace TaskbarLumos.Control;

public sealed class BrightnessController
{
    private const uint MONITOR_DEFAULTTONEAREST = 2;
    private static int _currentColorTemp = 6500; // Default neutral (daylight)
    private static int _nightLightStrength = 0; // 0-100
    public bool TryGetBrightnessAtPoint(int x, int y, out int currentPercent, out string message)
    {
        currentPercent = 0;

        // 1) External monitors (DDC/CI)
        if (TryGetBrightnessDdcci(x, y, out currentPercent, out message))
            return true;

        // 2) Internal display (WMI/CIM) – not per-monitor, but best-effort
        if (TryGetBrightnessCim(out currentPercent, out message))
            return true;

        message = message ?? "GetBrightness failed.";
        return false;
    }
    public bool TrySetBrightnessAtPoint(int x, int y, int newPercent, out string message)
    {
        newPercent = Math.Clamp(newPercent, 0, 100);

        // 1) External monitors (DDC/CI)
        if (TrySetBrightnessDdcci(x, y, newPercent, out message))
            return true;

        // 2) Internal display (WMI/CIM)
        if (TrySetBrightnessCim(newPercent, out message))
            return true;

        message = message ?? "SetBrightness failed.";
        return false;
    }
    private static bool TryGetBrightnessDdcci(int x, int y, out int currentPercent, out string message)
    {
        currentPercent = 0;
        message = "";

        try
        {
            var pt = new POINT { x = x, y = y };
            var hMonitor = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
            if (hMonitor == IntPtr.Zero)
            {
                message = "DDCCI(get): MonitorFromPoint returned null.";
                return false;
            }

            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out var count) || count == 0)
            {
                message = "DDCCI(get): No physical monitors for this HMONITOR.";
                return false;
            }

            var arr = new PHYSICAL_MONITOR[count];
            if (!GetPhysicalMonitorsFromHMONITOR(hMonitor, count, arr))
            {
                message = "DDCCI(get): GetPhysicalMonitorsFromHMONITOR failed.";
                return false;
            }

            try
            {
                var phys = arr[0].hPhysicalMonitor;
                if (!GetMonitorBrightness(phys, out var min, out var cur, out var max))
                {
                    message = "DDCCI(get): GetMonitorBrightness failed.";
                    return false;
                }

                currentPercent = (int)Math.Round((cur - min) * 100.0 / (max - min));
                message = $"DDCCI(get) brightness: {currentPercent}%";
                return true;
            }
            finally
            {
                DestroyPhysicalMonitors(count, arr);
            }
        }
        catch (Exception ex)
        {
            message = "DDCCI(get) exception: " + ex.Message;
            return false;
        }
    }
    private static bool TrySetBrightnessDdcci(int x, int y, int newPercent, out string message)
    {
        message = "";

        try
        {
            var pt = new POINT { x = x, y = y };
            var hMonitor = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
            if (hMonitor == IntPtr.Zero)
            {
                message = "DDCCI(set): MonitorFromPoint returned null.";
                return false;
            }

            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out var count) || count == 0)
            {
                message = "DDCCI(set): No physical monitors for this HMONITOR.";
                return false;
            }

            var arr = new PHYSICAL_MONITOR[count];
            if (!GetPhysicalMonitorsFromHMONITOR(hMonitor, count, arr))
            {
                message = "DDCCI(set): GetPhysicalMonitorsFromHMONITOR failed.";
                return false;
            }

            try
            {
                var phys = arr[0].hPhysicalMonitor;
                if (!GetMonitorBrightness(phys, out var min, out var cur, out var max))
                {
                    message = "DDCCI(set): GetMonitorBrightness failed.";
                    return false;
                }

                int next = (int)Math.Round(min + (newPercent / 100.0) * (max - min));
                next = Math.Clamp(next, (int)min, (int)max);

                if (!SetMonitorBrightness(phys, (uint)next))
                {
                    message = "DDCCI(set): SetMonitorBrightness failed.";
                    return false;
                }

                message = $"DDCCI(set): {cur} -> {next} (target {newPercent}%)";
                return true;
            }
            finally
            {
                DestroyPhysicalMonitors(count, arr);
            }
        }
        catch (Exception ex)
        {
            message = "DDCCI(set) exception: " + ex.Message;
            return false;
        }
    }

    private static bool TryGetBrightnessCim(out int currentPercent, out string message)
    {
        currentPercent = 0;
        message = "";

        try
        {
            using var session = CimSession.Create(null);
            const string ns = @"root/WMI";

            foreach (var inst in session.EnumerateInstances(ns, "WmiMonitorBrightness"))
            {
                var activeObj = inst.CimInstanceProperties["Active"]?.Value;
                bool active = activeObj is bool b && b;
                if (!active) continue;

                var curObj = inst.CimInstanceProperties["CurrentBrightness"]?.Value;
                if (curObj == null) continue;

                currentPercent = Convert.ToInt32(curObj);
                message = $"CIM(get) brightness: {currentPercent}%";
                return true;
            }

            message = "CIM(get): Could not find Active WmiMonitorBrightness instance.";
            return false;
        }
        catch (Exception ex)
        {
            message = "CIM(get) exception: " + ex.Message;
            return false;
        }
    }

    private static bool TrySetBrightnessCim(int newPercent, out string message)
    {
        message = "";

        try
        {
            using var session = CimSession.Create(null);
            const string ns = @"root/WMI";

            byte? current = null;
            string? instanceName = null;

            foreach (var inst in session.EnumerateInstances(ns, "WmiMonitorBrightness"))
            {
                var activeObj = inst.CimInstanceProperties["Active"]?.Value;
                bool active = activeObj is bool b && b;
                if (!active) continue;

                current = Convert.ToByte(inst.CimInstanceProperties["CurrentBrightness"]?.Value);
                instanceName = inst.CimInstanceProperties["InstanceName"]?.Value?.ToString();
                break;
            }

            if (current is null || string.IsNullOrWhiteSpace(instanceName))
            {
                message = "CIM(set): Could not find Active WmiMonitorBrightness instance.";
                return false;
            }

            CimInstance? methodsInst = null;
            foreach (var inst in session.EnumerateInstances(ns, "WmiMonitorBrightnessMethods"))
            {
                var activeObj = inst.CimInstanceProperties["Active"]?.Value;
                bool active = activeObj is bool b && b;
                if (!active) continue;

                var name = inst.CimInstanceProperties["InstanceName"]?.Value?.ToString();
                if (string.Equals(name, instanceName, StringComparison.OrdinalIgnoreCase))
                {
                    methodsInst = inst;
                    break;
                }
            }

            if (methodsInst is null)
            {
                message = "CIM(set): No matching WmiMonitorBrightnessMethods instance.";
                return false;
            }

            var parameters = new CimMethodParametersCollection
            {
                CimMethodParameter.Create("Brightness", (byte)newPercent, CimFlags.In),
                CimMethodParameter.Create("Timeout", (uint)0, CimFlags.In),
            };

            session.InvokeMethod(ns, methodsInst, "WmiSetBrightness", parameters);

            message = $"CIM(set): {current} -> {newPercent}";
            return true;
        }
        catch (Exception ex)
        {
            message = "CIM(set) exception: " + ex.Message;
            return false;
        }
    }
    public bool TryAdjustBrightnessAtPoint(int x, int y, int wheelDelta, int step, out int newPercent, out string message){
        newPercent = 0;

        // 1) Try DDCCI first (external monitors usually).
        if (TryAdjustBrightnessDdcci(x, y, wheelDelta, step, out newPercent, out message))
            return true;

        // 2) Fallback: CIM/WMI for internal laptop display.
        if (TryAdjustBrightnessCim(wheelDelta, step, out newPercent, out var cimMsg))
        {
            message = cimMsg;
            return true;
        }

        message = message + " | " + cimMsg;
        return false;
    }
    private static bool TryAdjustBrightnessDdcci(int x, int y, int wheelDelta, int step, out int newPercent, out string message)
    {
        newPercent = 0;
        try
        {
            var pt = new POINT { x = x, y = y };
            var hMonitor = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
            if (hMonitor == IntPtr.Zero)
            {
                message = "DDCCI: MonitorFromPoint returned null.";
                return false;
            }

            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out var count) || count == 0)
            {
                message = "DDCCI: No physical monitors for this HMONITOR.";
                return false;
            }

            var arr = new PHYSICAL_MONITOR[count];
            if (!GetPhysicalMonitorsFromHMONITOR(hMonitor, count, arr))
            {
                message = "DDCCI: GetPhysicalMonitorsFromHMONITOR failed.";
                return false;
            }

            try
            {
                var phys = arr[0].hPhysicalMonitor;

                if (!GetMonitorBrightness(phys, out var min, out var cur, out var max))
                {
                    message = "DDCCI: GetMonitorBrightness failed.";
                    return false;
                }

                int direction = Math.Sign(wheelDelta);
                int next = (int)cur + direction * step;
                next = Math.Clamp(next, (int)min, (int)max);

                if (!SetMonitorBrightness(phys, (uint)next))
                {
                    message = "DDCCI: SetMonitorBrightness failed.";
                    return false;
                }

                // Normalize to 0-100 for OSD
                newPercent = (int)Math.Round((next - min) * 100.0 / (max - min));
                message = $"DDCCI brightness: {cur} → {next} (min={min}, max={max})";
                return true;
            }
            finally
            {
                DestroyPhysicalMonitors(count, arr);
            }
        }
        catch (Exception ex)
        {
            message = $"DDCCI exception: {ex.Message}";
            return false;
        }
    }

    public bool TryAdjustContrastAtPoint(int x, int y, int wheelDelta, int step, out string message)
    {
        try
        {
            var pt = new POINT { x = x, y = y };
            var hMonitor = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
            if (hMonitor == IntPtr.Zero)
            {
                message = "Contrast: MonitorFromPoint returned null.";
                return false;
            }

            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out var count) || count == 0)
            {
                message = "Contrast: No physical monitors for this HMONITOR.";
                return false;
            }

            var arr = new PHYSICAL_MONITOR[count];
            if (!GetPhysicalMonitorsFromHMONITOR(hMonitor, count, arr))
            {
                message = "Contrast: GetPhysicalMonitorsFromHMONITOR failed.";
                return false;
            }

            try
            {
                var phys = arr[0].hPhysicalMonitor;

                if (!GetMonitorContrast(phys, out var min, out var cur, out var max))
                {
                    message = "Contrast: not supported by this monitor (hardware).";
                    return false;
                }

                int direction = Math.Sign(wheelDelta);
                int next = (int)cur + direction * step;
                next = Math.Clamp(next, (int)min, (int)max);

                if (!SetMonitorContrast(phys, (uint)next))
                {
                    message = $"Contrast: SetMonitorContrast failed.";
                    return false;
                }

                message = $"Contrast: {cur} → {next} (min={min}, max={max})";
                return true;
            }
            finally
            {
                DestroyPhysicalMonitors(count, arr);
            }
        }
        catch (Exception ex)
        {
            message = $"Contrast exception: {ex.Message}";
            return false;
        }
    }

    public bool TryAdjustColorTemperatureAtPoint(int x, int y, int wheelDelta, int step, out string message)
    {
        // Color temp range: 2700K (warm/red) to 6500K (cool/blue)
        // FIXED: step is now in Kelvin directly (not step * 100)

        int direction = Math.Sign(wheelDelta);
        // int stepKelvin = step * 50; // Scale step appropriately (step=2 means 100K per scroll)
        _currentColorTemp += direction * step;
        _currentColorTemp = Math.Clamp(_currentColorTemp, 2700, 6500);

        try
        {
            // Get DC for the primary monitor (gamma ramp affects all monitors system-wide)
            IntPtr hdc = GetDC(IntPtr.Zero);
            if (hdc == IntPtr.Zero)
            {
                message = "ColorTemp: GetDC failed.";
                return false;
            }

            try
            {
                ApplyColorTemperatureGammaRamp(hdc, _currentColorTemp);
                message = $"ColorTemp: {_currentColorTemp}K";
                return true;
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, hdc);
            }
        }
        catch (Exception ex)
        {
            message = $"ColorTemp exception: {ex.Message}";
            return false;
        }
    }

    private static void ApplyColorTemperatureGammaRamp(IntPtr hdc, int kelvin)
    {
        // Simple color temp algorithm: warm = boost red, reduce blue; cool = opposite
        // Kelvin range: 2700 (warm) to 6500 (cool)

        float t = (kelvin - 2700f) / (6500f - 2700f); // 0 = warm, 1 = cool
        t = Math.Clamp(t, 0f, 1f);

        ushort[] ramp = new ushort[256 * 3]; // R, G, B channels

        for (int i = 0; i < 256; i++)
        {
            ushort val = (ushort)(i * 256);

            // Red channel: boost at low temps (warm)
            ramp[i] = (ushort)Math.Clamp(val * (1.0f + (1.0f - t) * 0.3f), 0, 65535);

            // Green channel: neutral
            ramp[256 + i] = val;

            // Blue channel: boost at high temps (cool)
            ramp[512 + i] = (ushort)Math.Clamp(val * (1.0f + t * 0.2f), 0, 65535);
        }

        SetDeviceGammaRamp(hdc, ramp);
    }
    private bool TryAdjustBlueLightDdcci(int x, int y, int wheelDelta, int step, out string message)
    {
        message = "";

        var pt = new POINT { x = x, y = y };
        var hMonitor = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
        if (hMonitor == IntPtr.Zero) { message = "BlueLight: MonitorFromPoint null."; return false; }

        if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out var count) || count == 0)
        { message = "BlueLight: No physical monitors."; return false; }

        var arr = new PHYSICAL_MONITOR[count];
        if (!GetPhysicalMonitorsFromHMONITOR(hMonitor, count, arr))
        { message = "BlueLight: GetPhysicalMonitorsFromHMONITOR failed."; return false; }

        try
        {
            var phys = arr[0].hPhysicalMonitor;

            // Prefer Blue Gain (VCP 0x1A)
            const byte VCP_BLUE_GAIN = 0x1A; // Video Gain Blue [web:37]
            if (TryGetVcp(phys, VCP_BLUE_GAIN, out var cur, out var max, out _))
            {
                int direction = Math.Sign(wheelDelta);
                int next = (int)cur - direction * step;   // scrolling up => reduce blue (more warm)
                next = Math.Clamp(next, 0, (int)max);

                if (TrySetVcp(phys, VCP_BLUE_GAIN, (uint)next, out var setMsg))
                {
                    message = $"Blue Light (DDC): BlueGain {cur}->{next} ({setMsg})";
                    return true;
                }
            }

            // Fallback: Color preset (VCP 0x14) Warm/Neutral/Cool (monitor-specific)
            const byte VCP_COLOR_PRESET = 0x14; // Select Color Preset [web:37]
            // Example mapping seen on some monitors: Warm=0x04, Neutral=0x05, Cool=0x08 [web:40]
            uint preset = (wheelDelta > 0) ? 0x04u : 0x08u;

            if (TrySetVcp(phys, VCP_COLOR_PRESET, preset, out var presetMsg))
            {
                message = $"Blue Light (DDC): ColorPreset set to 0x{preset:X2} ({presetMsg})";
                return true;
            }

            message = "Blue Light: DDC unsupported (no BlueGain/ColorPreset).";
            return false;
        }
        finally
        {
            DestroyPhysicalMonitors(count, arr);
        }
    }

    public bool TryAdjustNightLightStrength(int wheelDelta, int step, out string message)
    {
        // Night light strength: 0 (off) to 100 (max warm/red tint)
        int direction = Math.Sign(wheelDelta);
        _nightLightStrength += direction * step;
        _nightLightStrength = Math.Clamp(_nightLightStrength, 0, 100);

        try
        {
            // FIXED: Use GetDC instead of CreateDC, and ReleaseDC properly
            IntPtr hdc = GetDC(IntPtr.Zero);
            if (hdc == IntPtr.Zero)
            {
                message = "NightLight: GetDC failed.";
                return false;
            }

            try
            {
                ApplyNightLightGammaRamp(hdc, _nightLightStrength);
                message = $"Night Light: {_nightLightStrength}% strength";
                return true;
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, hdc);
            }
        }
        catch (Exception ex)
        {
            message = $"NightLight exception: {ex.Message}";
            return false;
        }
    }

    public bool TryAdjustNightLightStrengthAtPoint(int x, int y, int wheelDelta, int step, out string message)
    {
        // 1) Try DDC/CI on the monitor at (x,y)
        if (TryAdjustBlueLightDdcci(x, y, wheelDelta, step, out message))
            return true;

        // 2) If DDC not supported, keep old gamma-ramp path (may not work under HDR)
        return TryAdjustNightLightStrength(wheelDelta, step, out message);
    }

    private static void ApplyNightLightGammaRamp(IntPtr hdc, int strength)
    {
        // Night light: reduce blue, boost red based on strength (0-100)
        float intensity = strength / 100f;

        ushort[] ramp = new ushort[256 * 3];

        for (int i = 0; i < 256; i++)
        {
            ushort val = (ushort)(i * 256);

            // Red: boost slightly
            ramp[i] = (ushort)Math.Clamp(val * (1.0f + intensity * 0.4f), 0, 65535);

            // Green: slight reduction
            ramp[256 + i] = (ushort)Math.Clamp(val * (1.0f - intensity * 0.2f), 0, 65535);

            // Blue: reduce significantly (main night light effect)
            ramp[512 + i] = (ushort)Math.Clamp(val * (1.0f - intensity * 0.7f), 0, 65535);
        }

        SetDeviceGammaRamp(hdc, ramp);
    }
    private static bool TryGetVcp(IntPtr physMon, byte code, out uint cur, out uint max, out string msg)
    {
        msg = "";
        cur = 0;
        max = 0;

        if (!GetVCPFeatureAndVCPFeatureReply(physMon, code, IntPtr.Zero, out cur, out max))
        {
            msg = $"VCP 0x{code:X2} not supported (Get failed, err={Marshal.GetLastWin32Error()})";
            return false;
        }

        msg = $"VCP 0x{code:X2} cur={cur} max={max}";
        return true;
    }

    private static bool TrySetVcp(IntPtr physMon, byte code, uint value, out string msg)
    {
        msg = "";
        if (!SetVCPFeature(physMon, code, value))
        {
            msg = $"VCP 0x{code:X2} set failed (err={Marshal.GetLastWin32Error()})";
            return false;
        }

        msg = $"VCP 0x{code:X2} set={value}";
        return true;
    }

    private static bool TryAdjustBrightnessCim(int wheelDelta, int step, out int newPercent, out string message)
    {
        newPercent = 0;
        message = "";

        try
        {
            using var session = CimSession.Create(null);
            const string ns = @"root/WMI";

            byte? current = null;
            string? instanceName = null;

            foreach (var inst in session.EnumerateInstances(ns, "WmiMonitorBrightness"))
            {
                var activeObj = inst.CimInstanceProperties["Active"]?.Value;
                bool active = activeObj is bool b && b;
                if (!active) continue;

                current = Convert.ToByte(inst.CimInstanceProperties["CurrentBrightness"]?.Value);
                instanceName = inst.CimInstanceProperties["InstanceName"]?.Value?.ToString();
                break;
            }

            if (current is null || string.IsNullOrWhiteSpace(instanceName))
            {
                message = "CIM: Could not find Active WmiMonitorBrightness instance.";
                return false;
            }

            int direction = Math.Sign(wheelDelta);
            int next = (int)current + direction * step;
            next = Math.Clamp(next, 0, 100);

            CimInstance? methodsInst = null;
            foreach (var inst in session.EnumerateInstances(ns, "WmiMonitorBrightnessMethods"))
            {
                var activeObj = inst.CimInstanceProperties["Active"]?.Value;
                bool active = activeObj is bool b && b;
                if (!active) continue;

                var name = inst.CimInstanceProperties["InstanceName"]?.Value?.ToString();
                if (string.Equals(name, instanceName, StringComparison.OrdinalIgnoreCase))
                {
                    methodsInst = inst;
                    break;
                }
            }

            if (methodsInst is null)
            {
                message = "CIM: No matching WmiMonitorBrightnessMethods instance for the active display.";
                return false;
            }

            var parameters = new CimMethodParametersCollection
            {
                CimMethodParameter.Create("Brightness", (byte)next, CimFlags.In),
                CimMethodParameter.Create("Timeout", (uint)0, CimFlags.In),
            };

            var result = session.InvokeMethod(ns, methodsInst, "WmiSetBrightness", parameters);
            var rv = result?.ReturnValue?.Value;

            newPercent = next;
            message = $"CIM brightness {current} -> {next} (ReturnValue={rv ?? "null"})";
            return true;
        }
        catch (Exception ex)
        {
            message = "CIM exception: " + ex.Message;
            return false;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int x; public int y; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct PHYSICAL_MONITOR
    {
        public IntPtr hPhysicalMonitor;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szPhysicalMonitorDescription;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("Dxva2.dll", SetLastError = true)]
    private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint pdwNumberOfPhysicalMonitors);

    [DllImport("Dxva2.dll", SetLastError = true)]
    private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint dwPhysicalMonitorArraySize, [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    [DllImport("Dxva2.dll", SetLastError = true)]
    private static extern bool DestroyPhysicalMonitors(uint dwPhysicalMonitorArraySize, [In] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    [DllImport("Dxva2.dll", SetLastError = true)]
    private static extern bool GetMonitorBrightness(IntPtr hMonitor, out uint pdwMinimumBrightness, out uint pdwCurrentBrightness, out uint pdwMaximumBrightness);

    [DllImport("Dxva2.dll", SetLastError = true)]
    private static extern bool SetMonitorBrightness(IntPtr hMonitor, uint dwNewBrightness);

    [DllImport("Dxva2.dll", SetLastError = true)]
    private static extern bool GetMonitorContrast(IntPtr hMonitor, out uint pdwMinimumContrast, out uint pdwCurrentContrast, out uint pdwMaximumContrast);

    [DllImport("Dxva2.dll", SetLastError = true)]
    private static extern bool SetMonitorContrast(IntPtr hMonitor, uint dwNewContrast);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern bool SetDeviceGammaRamp(IntPtr hdc, ushort[] lpRamp);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern bool GetDeviceGammaRamp(IntPtr hdc, ushort[] lpRamp);
    [DllImport("Dxva2.dll", SetLastError = true)]
    private static extern bool GetVCPFeatureAndVCPFeatureReply(
        IntPtr hMonitor,
        byte bVCPCode,
        IntPtr pvct,               // can be null
        out uint pdwCurrentValue,
        out uint pdwMaximumValue);

    [DllImport("Dxva2.dll", SetLastError = true)]
    private static extern bool SetVCPFeature(
        IntPtr hMonitor,
        byte bVCPCode,
        uint dwNewValue);

}
