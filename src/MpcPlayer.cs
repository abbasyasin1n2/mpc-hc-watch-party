using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

/// Drives MPC-HC through its remote-control API: https://github.com/clsid2/mpc-hc/blob/develop/src/mpc-hc/MpcApi.h
public class MpcPlayer : NativeWindow, IPlayer
{
    const int WM_COPYDATA = 0x4A;
    const uint Connect = 0x50000000, LoadState = 0x50000001, PlayMode = 0x50000002, NowPlaying = 0x50000003,
        CurrentPosition = 0x50000007, NotifySeek = 0x50000008, EndOfStream = 0x50000009, Disconnect = 0x5000000B,
        Play = 0xA0000004, Pause = 0xA0000005, SetPosition = 0xA0002000, GetCurrentPosition = 0xA0003004,
        SetRate = 0xA0004008, OsdMessage = 0xA0005000;

    [StructLayout(LayoutKind.Sequential)]
    struct CopyData { public UIntPtr Command; public int Size; public IntPtr Data; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct OsdData
    {
        public int Corner, Milliseconds;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Text;
    }

    [DllImport("user32.dll")]
    static extern IntPtr SendMessageTimeout(IntPtr window, int message, IntPtr sender, ref CopyData data, int flags, int timeout, out IntPtr result);
    [DllImport("user32.dll")]
    static extern bool IsWindow(IntPtr window);

    IntPtr mpc;
    double position;

    public bool HasFile { get; private set; }
    public bool Paused { get; private set; }
    public double Duration { get; private set; }
    public bool Running { get { return IsWindow(mpc); } }

    public event Action FileOpened = delegate { }, FileClosed = delegate { }, PlayStateChanged = delegate { },
        ReachedEnd = delegate { }, Closed = delegate { };
    public event Action<double> Seeked = delegate { };

    public MpcPlayer()
    {
        CreateHandle(new CreateParams());
    }

    public static string Find()
    {
        var found = new List<string>();
        foreach (var hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
                using (var root = RegistryKey.OpenBaseKey(hive, view))
                using (var key = root.OpenSubKey(@"Software\MPC-HC\MPC-HC"))
                    if (key != null) found.Add(key.GetValue("ExePath") as string);
        found.Add(Environment.ExpandEnvironmentVariables(@"%ProgramW6432%\MPC-HC\mpc-hc64.exe"));
        return found.FirstOrDefault(File.Exists);
    }

    public void Start(string exe)
    {
        // /new: without it an MPC-HC that is already open swallows the command line.
        Process.Start(exe, "/new /slave " + Handle.ToInt64()).Dispose();
    }

    public double GetPosition()
    {
        Send(GetCurrentPosition, "");   // MPC-HC answers before this returns
        return position;
    }

    public void SetPaused(bool paused) { Send(paused ? Pause : Play, ""); }
    public void Seek(double seconds) { Send(SetPosition, seconds.ToString("F3", CultureInfo.InvariantCulture)); }
    public void SetSpeed(double rate) { Send(SetRate, rate.ToString(CultureInfo.InvariantCulture)); }

    public void ShowMessage(string text)
    {
        var osd = new OsdData { Corner = 1, Milliseconds = 3000, Text = text };
        int size = Marshal.SizeOf(osd);
        var memory = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(osd, memory, false);
            Send(OsdMessage, memory, size);
        }
        finally { Marshal.FreeHGlobal(memory); }
    }

    void Send(uint command, string text)
    {
        var memory = Marshal.StringToHGlobalUni(text);
        try { Send(command, memory, (text.Length + 1) * 2); }
        finally { Marshal.FreeHGlobal(memory); }
    }

    void Send(uint command, IntPtr memory, int size)
    {
        var data = new CopyData { Command = new UIntPtr(command), Size = size, Data = memory };
        IntPtr result;
        SendMessageTimeout(mpc, WM_COPYDATA, Handle, ref data, 2 /* SMTO_ABORTIFHUNG */, 2000, out result);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg != WM_COPYDATA)
        {
            base.WndProc(ref m);
            return;
        }
        var data = (CopyData)Marshal.PtrToStructure(m.LParam, typeof(CopyData));
        string text = data.Data == IntPtr.Zero ? "" : Marshal.PtrToStringUni(data.Data, data.Size / 2).TrimEnd('\0');
        uint command = (uint)data.Command.ToUInt64();
        if (command == Connect && !Running) mpc = m.WParam;
        else if (m.WParam == mpc) Dispatch(command, text);
    }

    void Dispatch(uint command, string text)
    {
        switch (command)
        {
            case LoadState:
                if (text != "2") CloseFile();
                break;
            case NowPlaying:   // title|author|description|path|duration, sent again when track details change
                Duration = Number(text.Substring(text.LastIndexOf('|') + 1));
                if (HasFile) break;
                HasFile = true;
                FileOpened();
                break;
            case PlayMode:
                Paused = text != "0";
                PlayStateChanged();
                break;
            case CurrentPosition:
                position = Number(text);
                break;
            case NotifySeek:
                position = Number(text);
                Seeked(position);
                break;
            case EndOfStream:
                ReachedEnd();
                break;
            case Disconnect:
                mpc = IntPtr.Zero;
                CloseFile();
                Closed();
                break;
        }
    }

    void CloseFile()
    {
        if (!HasFile) return;
        HasFile = false;
        FileClosed();
    }

    static double Number(string text)
    {
        double value;
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        return value;
    }
}
