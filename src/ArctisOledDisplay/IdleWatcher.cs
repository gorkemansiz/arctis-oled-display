using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ArctisOledDisplay;

/// <summary>Watches the lock screen, the monitors and the last use of mouse or keyboard.</summary>
public sealed class IdleWatcher : NativeWindow, IDisposable
{
    const int WM_POWERBROADCAST = 0x218, PBT_POWERSETTINGCHANGE = 0x8013;
    static Guid consoleDisplayState = new("6fe69556-704a-47a0-8f24-c28d936fda47");

    readonly IntPtr registration;
    volatile bool locked, displayOff;

    public Presence Current => new(locked, displayOff, SinceInput());

    public IdleWatcher()
    {
        CreateHandle(new CreateParams());
        registration = RegisterPowerSettingNotification(Handle, ref consoleDisplayState, 0);
        SystemEvents.SessionSwitch += OnSessionSwitch;
    }

    void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock) locked = true;
        else if (e.Reason == SessionSwitchReason.SessionUnlock) locked = false;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_POWERBROADCAST && m.WParam == PBT_POWERSETTINGCHANGE
            && Marshal.PtrToStructure<Guid>(m.LParam) == consoleDisplayState)
            displayOff = Marshal.ReadInt32(m.LParam, 20) == 0; // after the GUID and the data length; 0 = off
        base.WndProc(ref m);
    }

    static TimeSpan SinceInput()
    {
        var last = new LastInput { Size = (uint)Marshal.SizeOf<LastInput>() };
        return GetLastInputInfo(ref last)
            ? TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - last.Tick)) // both wrap after 49 days
            : TimeSpan.Zero;
    }

    struct LastInput { public uint Size, Tick; }

    [DllImport("user32.dll")]
    static extern bool GetLastInputInfo(ref LastInput info);

    public void Dispose()
    {
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        if (registration != IntPtr.Zero) UnregisterPowerSettingNotification(registration);
        DestroyHandle();
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr RegisterPowerSettingNotification(IntPtr recipient, ref Guid setting, int flags);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UnregisterPowerSettingNotification(IntPtr handle);
}
