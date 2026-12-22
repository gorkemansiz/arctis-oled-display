using System.Runtime.InteropServices;

namespace ArctisOledDisplay.Data;

public sealed record VolumeState(string DeviceId, int Percent, bool Muted);

/// <summary>Follows the volume of the output Windows plays through.</summary>
public sealed class VolumeWatcher(Func<VolumeState?> read)
{
    public VolumeState? Current { get; private set; }

    /// <summary>True when the level or mute changed. Switching to another output is not a change.</summary>
    public bool Refresh()
    {
        var before = Current;
        Current = read();
        return before != null && Current != null && before != Current && before.DeviceId == Current.DeviceId;
    }

    public static VolumeState? ReadDefaultOutput()
    {
        object? enumerator = null, device = null, volume = null;
        try
        {
            enumerator = new MMDeviceEnumerator();
            if (((IMMDeviceEnumerator)enumerator).GetDefaultAudioEndpoint(0, 0, out var d) != 0) return null; // no output
            device = d;
            var iid = typeof(IAudioEndpointVolume).GUID;
            if (d.GetId(out var id) != 0 || d.Activate(ref iid, 23, 0, out volume) != 0) return null;
            var v = (IAudioEndpointVolume)volume;
            if (v.GetMasterVolumeLevelScalar(out float level) != 0 || v.GetMute(out bool muted) != 0) return null;
            return new VolumeState(id, (int)Math.Round(level * 100), muted);
        }
        catch (Exception e) when (e is COMException or InvalidCastException) { return null; } // audio service restarting
        finally
        {
            foreach (var o in new[] { volume, device, enumerator })
                if (o != null) Marshal.ReleaseComObject(o);
        }
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumerator;

    // Only the methods used here are declared properly, the others just keep the COM order.
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints();
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object result);
        void OpenPropertyStore();
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        void RegisterControlChangeNotify();
        void UnregisterControlChangeNotify();
        void GetChannelCount();
        void SetMasterVolumeLevel();
        void SetMasterVolumeLevelScalar();
        void GetMasterVolumeLevel();
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        void SetChannelVolumeLevel();
        void SetChannelVolumeLevelScalar();
        void GetChannelVolumeLevel();
        void GetChannelVolumeLevelScalar();
        void SetMute();
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool muted);
    }
}
