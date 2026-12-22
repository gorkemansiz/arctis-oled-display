using System.Collections.Concurrent;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace ArctisOledDisplay.Data;

/// <summary>Reports Bluetooth devices that connect to or leave this computer.</summary>
public sealed class BluetoothWatcher : IDisposable
{
    readonly Action<string, bool> changed;
    readonly List<DeviceWatcher> watchers = [];

    public BluetoothWatcher(Action<string, bool> changed)
    {
        this.changed = changed;
        Watch(BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected));
        Watch(BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected));
    }

    void Watch(string connectedDevices)
    {
        var names = new ConcurrentDictionary<string, string>();
        bool listed = false; // devices found before this were connected already
        var w = DeviceInformation.CreateWatcher(connectedDevices);
        w.Added += (_, d) =>
        {
            names[d.Id] = d.Name;
            if (listed && d.Name != "") changed(d.Name, true);
        };
        w.Removed += (_, d) =>
        {
            if (names.TryRemove(d.Id, out var name) && name != "") changed(name, false);
        };
        w.Updated += (_, _) => { }; // without this handler Windows does not report removals
        w.EnumerationCompleted += (_, _) => listed = true;
        w.Start();
        watchers.Add(w);
    }

    public void Dispose()
    {
        foreach (var w in watchers)
            if (w.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted) w.Stop();
    }
}
