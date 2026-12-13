// A shortcut on the desktop and one that starts PEAK with Windows. Both are ordinary .lnk files that can be
// deleted by hand at any time; nothing is written into the registry.
using System;
using System.IO;
using System.Reflection;

namespace RetroDeck
{
    partial class Deck
    {
        public static string DesktopFolder = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        public static string StartupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);

        static bool HasLink(string folder) { return folder.Length > 0 && File.Exists(Path.Combine(folder, "PEAK.lnk")); }

        void FlipLink(string folder)
        {
            string file = Path.Combine(folder, "PEAK.lnk");
            try
            {
                if (File.Exists(file)) { File.Delete(file); return; }
                string home = AppDomain.CurrentDomain.BaseDirectory;
                var shell = Type.GetTypeFromProgID("WScript.Shell");
                var tool = Activator.CreateInstance(shell);
                var link = shell.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, tool, new object[] { file });
                var kind = link.GetType();
                kind.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { Path.Combine(home, "PeakDeck.exe") });
                kind.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { home });
                kind.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            }
            catch (Exception) { Notice(T("THE SHORTCUT COULD NOT BE CHANGED|VERKNÜPFUNG NICHT MÖGLICH")); }
        }
    }
}
