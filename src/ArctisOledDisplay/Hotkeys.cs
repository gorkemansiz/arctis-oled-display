using System.Runtime.InteropServices;

namespace ArctisOledDisplay;

/// <summary>Ctrl+Alt+Left and Ctrl+Alt+Right, wherever the keyboard focus is.</summary>
public sealed class Hotkeys : NativeWindow, IDisposable
{
    const int WM_HOTKEY = 0x312, ModAlt = 1, ModControl = 2;
    readonly Action<int> browse;

    /// <summary>False when another program already owns one of the keys.</summary>
    public bool Registered { get; }

    public Hotkeys(Action<int> browse)
    {
        this.browse = browse;
        CreateHandle(new CreateParams());
        bool left = RegisterHotKey(Handle, 1, ModAlt | ModControl, (int)Keys.Left);
        bool right = RegisterHotKey(Handle, 2, ModAlt | ModControl, (int)Keys.Right);
        Registered = left && right;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY) browse(m.WParam == 1 ? -1 : +1);
        base.WndProc(ref m);
    }

    public void Dispose() => DestroyHandle(); // also frees the keys

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(IntPtr window, int id, int modifiers, int key);
}
