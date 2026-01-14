namespace TaskbarLumos.Hook;

public sealed class TaskbarWheelEventArgs : EventArgs
{
    public int Delta { get; }
    public string WindowClass { get; }
    public int X { get; }
    public int Y { get; }

    public TaskbarWheelEventArgs(int delta, string windowClass, int x, int y)
    {
        Delta = delta;
        WindowClass = windowClass;
        X = x;
        Y = y;
    }
}
