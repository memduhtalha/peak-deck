// Capture only one program (and its child processes), so Discord, games and the like
// do not move the displays. Needs Windows 10 version 2004 or newer.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroDeck
{
    [ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IActivateAudioInterfaceAsyncOperation
    {
        [PreserveSig] int GetActivateResult(out int result, [MarshalAs(UnmanagedType.IUnknown)] out object client);
    }

    [ComImport, Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IActivateAudioInterfaceCompletionHandler
    {
        [PreserveSig] int ActivateCompleted(IActivateAudioInterfaceAsyncOperation operation);
    }

    // how loud one audio session is right now
    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioMeterInformation
    {
        [PreserveSig] int GetPeakValue(out float peak);
    }

    // marker: the handler may be called from any thread
    [ComImport, Guid("94ea2b94-e9cc-49e0-c0ff-ee64ca8f5b90"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAgileObject { }

    public class ActivationDone : IActivateAudioInterfaceCompletionHandler, IAgileObject
    {
        public readonly ManualResetEvent Signal = new ManualResetEvent(false);
        public int ActivateCompleted(IActivateAudioInterfaceAsyncOperation operation) { Signal.Set(); return 0; }
    }

    public static class ProcessAudio
    {
        [DllImport("Mmdevapi.dll")]
        static extern int ActivateAudioInterfaceAsync([MarshalAs(UnmanagedType.LPWStr)] string path, ref Guid iid,
            IntPtr parameters, IActivateAudioInterfaceCompletionHandler handler, out IActivateAudioInterfaceAsyncOperation operation);

        internal static IAudioClient Open(int processId)
        {
            // AUDIOCLIENT_ACTIVATION_PARAMS: process loopback, this process id, include its children
            IntPtr blob = Marshal.AllocHGlobal(12);
            Marshal.WriteInt32(blob, 0, 1);
            Marshal.WriteInt32(blob, 4, processId);
            Marshal.WriteInt32(blob, 8, 0);
            // PROPVARIANT of type VT_BLOB (65)
            IntPtr variant = Marshal.AllocHGlobal(24);
            for (int i = 0; i < 24; i++) Marshal.WriteByte(variant, i, 0);
            Marshal.WriteInt16(variant, 0, 65);
            Marshal.WriteInt32(variant, 8, 12);
            Marshal.WriteIntPtr(variant, 16, blob);
            try
            {
                var done = new ActivationDone();
                Guid iid = typeof(IAudioClient).GUID;
                IActivateAudioInterfaceAsyncOperation operation;
                Marshal.ThrowExceptionForHR(ActivateAudioInterfaceAsync("VAD\\Process_Loopback", ref iid, variant, done, out operation));
                if (!done.Signal.WaitOne(3000)) throw new TimeoutException("audio activation");
                int result;
                object client;
                Marshal.ThrowExceptionForHR(operation.GetActivateResult(out result, out client));
                Marshal.ThrowExceptionForHR(result);
                return (IAudioClient)client;
            }
            finally
            {
                Marshal.FreeHGlobal(variant);
                Marshal.FreeHGlobal(blob);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct ProcessEntry
        {
            public uint Size, Usage, Id;
            public IntPtr Heap;
            public uint Module, Threads, Parent;
            public int Priority;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name;
        }

        [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint processId);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "Process32FirstW")] static extern bool First(IntPtr snapshot, ref ProcessEntry entry);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "Process32NextW")] static extern bool Next(IntPtr snapshot, ref ProcessEntry entry);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int id);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr process, int flags, System.Text.StringBuilder name, ref int size);

        static string PathOf(int id)
        {
            IntPtr h = OpenProcess(0x1000, false, id);
            if (h == IntPtr.Zero) return "";
            var sb = new System.Text.StringBuilder(520);
            int n = 520;
            QueryFullProcessImageName(h, 0, sb, ref n);
            CloseHandle(h);
            return sb.ToString();
        }

        // Processes that currently own an audio session on the default speakers.
        static Dictionary<int, float> SessionOwners()
        {
            var owners = new Dictionary<int, float>();       // process id -> current peak level
            try
            {
                var manager = (IAudioSessionManager2)Devices.Activate(Devices.Default(), typeof(IAudioSessionManager2));
                IAudioSessionEnumerator sessions;
                if (manager.GetSessionEnumerator(out sessions) != 0) return owners;
                int count;
                sessions.GetCount(out count);
                for (int i = 0; i < count; i++)
                {
                    object session;
                    if (sessions.GetSession(i, out session) != 0) continue;
                    uint pid;
                    ((IAudioSessionControl2)session).GetProcessId(out pid);
                    if (pid == 0) continue;
                    float peak = 0, had;
                    var meter = session as IAudioMeterInformation;
                    if (meter != null) meter.GetPeakValue(out peak);
                    owners[(int)pid] = owners.TryGetValue((int)pid, out had) ? Math.Max(had, peak) : peak;
                }
            }
            catch (Exception) { }
            return owners;
        }

        static int heard;           // the process that was audible last

        // The process to listen to for the player Windows calls appId, or 0 if it is not running.
        // Apple Music and Spotify use helper processes, so the one that really owns the sound wins.
        public static int Find(string appId)
        {
            if (string.IsNullOrEmpty(appId)) return 0;
            Dictionary<uint, string> names;
            Dictionary<uint, uint> parents;
            var candidates = Processes(appId, out names, out parents);
            return Pick(candidates, names, parents);
        }

        // All processes that belong to the player Windows calls appId.
        public static List<int> Processes(string appId, out Dictionary<uint, string> names, out Dictionary<uint, uint> parents)
        {
            bool apple = PlayerVolume.IsApple(appId);
            string wanted = appId.Split('!', '\\')[appId.Split('!', '\\').Length - 1];
            if (wanted.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) wanted = wanted.Substring(0, wanted.Length - 4);

            names = new Dictionary<uint, string>();
            parents = new Dictionary<uint, uint>();
            IntPtr snapshot = CreateToolhelp32Snapshot(2, 0);
            var entry = new ProcessEntry();
            entry.Size = (uint)Marshal.SizeOf(typeof(ProcessEntry));
            for (bool more = First(snapshot, ref entry); more; more = Next(snapshot, ref entry))
            {
                string name = entry.Name;
                if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4);
                names[entry.Id] = name;
                parents[entry.Id] = entry.Parent;
            }
            CloseHandle(snapshot);

            var candidates = new List<int>();
            foreach (var p in names)
            {
                bool match = apple ? p.Value.StartsWith("AppleMusic", StringComparison.OrdinalIgnoreCase) || p.Value.StartsWith("AMP", StringComparison.OrdinalIgnoreCase) && PathOf((int)p.Key).IndexOf("AppleMusicWin", StringComparison.OrdinalIgnoreCase) >= 0
                    : p.Value.Equals(wanted, StringComparison.OrdinalIgnoreCase)
                      || (p.Value.Length > 3 && appId.IndexOf(p.Value, StringComparison.OrdinalIgnoreCase) >= 0);
                if (match) candidates.Add((int)p.Key);
            }
            return candidates;
        }

        static int Pick(List<int> candidates, Dictionary<uint, string> names, Dictionary<uint, uint> parents)
        {
            if (candidates.Count == 0) return 0;

            // Listen to the process that is audible right now. Apple Music has two with an audio
            // session (the window and AMPLibraryAgent), and only one of them produces the sound.
            var owners = SessionOwners();
            int loudest = 0;
            float level = 0.0001f;
            foreach (int c in candidates)
            {
                float peak;
                if (owners.TryGetValue(c, out peak) && peak > level) { level = peak; loudest = c; }
            }
            if (loudest != 0) { heard = loudest; return loudest; }
            // silence (pause, gap between songs): stay with the one heard last
            if (candidates.Contains(heard) && owners.ContainsKey(heard)) return heard;
            foreach (int c in candidates) if (names[(uint)c].StartsWith("AMPLibraryAgent", StringComparison.OrdinalIgnoreCase) && owners.ContainsKey(c)) return c;
            foreach (int c in candidates) if (owners.ContainsKey(c)) return c;

            // nothing plays yet: the top process of the app (its parent is not the same program)
            foreach (int c in candidates)
            {
                string parent;
                if (names.TryGetValue(parents[(uint)c], out parent) && parent.Equals(names[(uint)c], StringComparison.OrdinalIgnoreCase)) continue;
                return c;
            }
            return candidates[0];
        }
    }
}
