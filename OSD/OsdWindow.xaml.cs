using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace TaskbarLumos.OSD;

public partial class OsdWindow : Window
{
    public OsdWindow()
    {
        InitializeComponent();
        Opacity = 0;
    }

    public void SetModeAndValue(string mode, int value0to100)
    {
        value0to100 = Math.Clamp(value0to100, 0, 100);
        
        // Map mode to Segoe MDL2 Assets icon
        IconText.Text = mode switch
        {
            "Volume" => "\uE767",           // Speaker icon
            "Brightness" => "\uE706",       // Sun/brightness icon
            "Contrast" => "\uE793",         // Adjustments icon
            "Color Temp" => "\uE793",       // Color temperature (palette)
            "Night Light" => "\uE708",      // Half moon icon
            _ => "\uE706"                   // Default to brightness
        };
        
        Bar.Value = value0to100;
        ValueText.Text = value0to100.ToString();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        
        // Non-activating + toolwindow + click-through (OSD shouldn't steal focus).
        int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
        ex |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT;
        SetWindowLong(hwnd, GWL_EXSTYLE, ex);
        
        // Clear accent for proper transparency
        TryClearAccent(hwnd);
    }

    private static void TryClearAccent(IntPtr hwnd)
    {
        try
        {
            var accent = new AccentPolicy
            {
                AccentState = AccentState.ACCENT_DISABLED,
                AccentFlags = 0,
                GradientColor = 0,
                AnimationId = 0
            };
            int size = Marshal.SizeOf<AccentPolicy>();
            IntPtr mem = Marshal.AllocHGlobal(size);
            Marshal.StructureToPtr(accent, mem, false);
            var data = new WindowCompositionAttributeData
            {
                Attribute = WindowCompositionAttribute.WCA_ACCENT_POLICY,
                SizeOfData = size,
                Data = mem
            };
            SetWindowCompositionAttribute(hwnd, ref data);
            Marshal.FreeHGlobal(mem);
        }
        catch { }
    }

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    private enum AccentState
    {
        ACCENT_DISABLED = 0,
        ACCENT_ENABLE_GRADIENT = 1,
        ACCENT_ENABLE_TRANSPARENTGRADIENT = 2,
        ACCENT_ENABLE_BLURBEHIND = 3,
        ACCENT_ENABLE_ACRYLICBLURBEHIND = 4,
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public AccentState AccentState;
        public int AccentFlags;
        public int GradientColor;
        public int AnimationId;
    }

    private enum WindowCompositionAttribute
    {
        WCA_ACCENT_POLICY = 19
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public WindowCompositionAttribute Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);
}
