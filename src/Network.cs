// What Windows knows about the connection: is there internet, and does every megabyte cost money?
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroDeck
{
    static class Network
    {
        [ComImport, Guid("DCB00008-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ICost { [PreserveSig] int GetCost(out uint cost, IntPtr destination); }

        public static volatile bool Offline, Metered;       // both false when Windows does not say
        public static volatile string Pretend;              // tests: "offline", "metered" or "fine"
        static int busy, askedAt = Environment.TickCount - 60000;

        // Called often, asks at most every eight seconds and never on the main thread.
        public static void Look()
        {
            if (Environment.TickCount - askedAt < 8000 && Pretend == null || Interlocked.Exchange(ref busy, 1) != 0) return;
            askedAt = Environment.TickCount;
            ThreadPool.QueueUserWorkItem(x => {
                bool offline = false, metered = false;
                object manager = null;
                try
                {
                    var type = Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B"));
                    manager = Activator.CreateInstance(type);
                    offline = !(bool)type.InvokeMember("IsConnectedToInternet", System.Reflection.BindingFlags.GetProperty, null, manager, null);
                    uint cost;
                    // 2 = a fixed amount, 4 = paid by use, 0x40000 = roaming
                    if (((ICost)manager).GetCost(out cost, IntPtr.Zero) == 0) metered = (cost & 0x40006) != 0;
                }
                catch (Exception) { }
                finally { if (manager != null) Marshal.ReleaseComObject(manager); }
                if (Pretend != null) { offline = Pretend == "offline"; metered = Pretend == "metered"; }
                Offline = offline; Metered = metered;
                busy = 0;
            });
        }
    }
}
