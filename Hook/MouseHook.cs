using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace TaskbarLumos.Hook;

public sealed class MouseHook : IDisposable
{
    public event EventHandler<TaskbarWheelEventArgs>? TaskbarDoubleClick;
    public event EventHandler<TaskbarWheelEventArgs>? TaskbarWheel;
    public event EventHandler<TaskbarWheelEventArgs>? TaskbarMiddleClick;
    private IntPtr _hookId = IntPtr.Zero;
    private LowLevelMouseProc? _proc;
    private uint _lastLeftUpTime;
    private POINT _lastLeftUpPt;
    private bool _lastLeftUpWasOnTaskbar;
    public void Start()
    {
        if (_hookId != IntPtr.Zero) return;
        


        _proc = HookCallback;
        
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule!;
        var hMod = GetModuleHandle(curModule.ModuleName);

        _hookId = SetWindowsHookEx(WH_MOUSE_LL, _proc, hMod, 0);
        if (_hookId == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error());
        
    }

    public void Stop()
    {
        if (_hookId == IntPtr.Zero) return;

        UnhookWindowsHookEx(_hookId);
        _hookId = IntPtr.Zero;
        _proc = null;
    }

    public void Dispose() => Stop();

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0)
            return CallNextHookEx(_hookId, nCode, wParam, lParam);

        // 1) Wheel over taskbar -> TaskbarWheel
        if (wParam == (IntPtr)WM_MOUSEWHEEL)
        {
            var data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

            int delta = unchecked((short)((data.mouseData >> 16) & 0xFFFF));

            var hwnd = WindowFromPoint(data.pt);
            var cls = GetWindowClassName(hwnd);

            if (IsTaskbarClass(cls))
            {
                TaskbarWheel?.Invoke(this,
                    new TaskbarWheelEventArgs(delta, cls, data.pt.x, data.pt.y));
            }
        }

        // 2) Middle click release over taskbar -> TaskbarMiddleClick
        if (wParam == (IntPtr)WM_MBUTTONUP)
        {
            var data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

            var hwnd = WindowFromPoint(data.pt);
            var cls = GetWindowClassName(hwnd);

            if (IsTaskbarClass(cls))
            {
                TaskbarMiddleClick?.Invoke(this,
                    new TaskbarWheelEventArgs(0, cls, data.pt.x, data.pt.y));
            }
        }
        // 3) Double click over taskbar -> TaskbarDoubleClick
            if (wParam == (IntPtr)WM_LBUTTONDBLCLK)
            {
                var data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                var hwnd = WindowFromPoint(data.pt);
                var cls = GetWindowClassName(hwnd);

                if (IsTaskbarClass(cls))
                    TaskbarDoubleClick?.Invoke(this, new TaskbarWheelEventArgs(0, cls, data.pt.x, data.pt.y));
            }
            // 3) Left button up over taskbar -> detect double click manually
            if (wParam == (IntPtr)WM_LBUTTONUP)
            {
                var data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                var hwnd = WindowFromPoint(data.pt);
                var cls = GetWindowClassName(hwnd);

                bool onTaskbar = IsTaskbarClass(cls);

                if (onTaskbar && _lastLeftUpWasOnTaskbar)
                {
                    uint dt = data.time - _lastLeftUpTime;
                    uint dbl = GetDoubleClickTime();

                    int dx = data.pt.x - _lastLeftUpPt.x;
                    int dy = data.pt.y - _lastLeftUpPt.y;

                    // small movement threshold so "double click" is stable
                    if (dt <= dbl && (dx * dx + dy * dy) <= (6 * 6))
                    {
                        TaskbarDoubleClick?.Invoke(this,
                            new TaskbarWheelEventArgs(0, cls, data.pt.x, data.pt.y));

                        // reset so triple-click doesn't fire twice
                        _lastLeftUpTime = 0;
                        _lastLeftUpWasOnTaskbar = false;

                        return CallNextHookEx(_hookId, nCode, wParam, lParam);
                    }
                }

                _lastLeftUpTime = data.time;
                _lastLeftUpPt = data.pt;
                _lastLeftUpWasOnTaskbar = onTaskbar;
            }
        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    private static bool IsTaskbarClass(string className) =>
        className is "Shell_TrayWnd" or "ShellTrayWnd" or "Shell_SecondaryTrayWnd" or "ShellSecondaryTrayWnd";

    private static string GetWindowClassName(IntPtr hwnd)
    {
        var sb = new StringBuilder(256);
        _ = GetClassName(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private const int WH_MOUSE_LL = 14;
    private const int WM_MOUSEWHEEL = 0x020A; 
    private const int WM_MBUTTONDOWN = 0x0207;
    private const int WM_MBUTTONUP = 0x0208;
    private const int WM_LBUTTONDBLCLK = 0x0203;
    private const int WM_LBUTTONUP = 0x0202;





    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT pt);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern uint GetDoubleClickTime();    
}
