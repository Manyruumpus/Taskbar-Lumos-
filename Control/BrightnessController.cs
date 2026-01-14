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

    public bool TryAdjustBrightnessAtPoint(int x, int y, int wheelDelta, int step, out int newPercent, out string message)
    {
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
}
