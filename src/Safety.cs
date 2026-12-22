// What keeps PEAK and its files safe: files are never half written, settings are kept at once,
// and an error is written down and survived.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;

namespace RetroDeck
{
    static class Safe
    {
        // First a new file beside the old one, then the two change places: a power cut leaves one of them whole.
        public static void Write(string file, IEnumerable<string> lines)
        {
            lock (Locked) if (Locked.Contains(file)) return;
            string fresh = file + ".new";
            using (var stream = new FileStream(fresh, FileMode.Create, FileAccess.Write))
            {
                var data = new UTF8Encoding(false).GetBytes(string.Join(Environment.NewLine, lines) + Environment.NewLine);
                stream.Write(data, 0, data.Length);
                stream.Flush(true);
            }
            if (!File.Exists(file)) { File.Move(fresh, file); return; }
            try { File.Replace(fresh, file, null); }
            catch (IOException) { File.Copy(fresh, file, true); File.Delete(fresh); }       // a drive that cannot do it
        }

        // A file that another program holds for a moment (OneDrive, a virus scanner) is asked for again for a second.
        // If it stays locked, it is not written later either: otherwise an empty list would take the place of the good one.
        public static string[] Read(string file)
        {
            for (int i = 0; ; i++)
                try { return File.ReadAllLines(file); }
                catch (FileNotFoundException) { throw; }
                catch (DirectoryNotFoundException) { throw; }
                catch (Exception ex)
                {
                    if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
                    if (i >= 10) { lock (Locked) Locked.Add(file); throw; }
                    System.Threading.Thread.Sleep(100);
                }
        }

        public static readonly HashSet<string> Locked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        static readonly object gate = new object();

        // crash.txt stays on this PC. It helps to find out what went wrong.
        public static void Note(Exception ex, string where)
        {
            try
            {
                lock (gate)
                {
                    string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.txt");
                    if (File.Exists(file) && new FileInfo(file).Length > 100000) File.Delete(file);
                    File.AppendAllText(file, string.Format("{0:yyyy-MM-dd HH:mm:ss}  PEAK {1}  {2}  ({3}){4}{5}{4}{4}", DateTime.Now, Updater.Embedded(), Environment.OSVersion, where, Environment.NewLine, ex));
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    partial class Deck
    {
        // ---------- errors ----------
        int failures;
        double failedAt = -100;

        // Writes the error down. True = go on; false = it comes again and again.
        public bool Survive(Exception ex, bool drawing)
        {
            Failure = ex.ToString();
            double t = clock.Elapsed.TotalSeconds;
            failures = t - failedAt > 10 ? 1 : failures + 1;
            failedAt = t;
            if (failures <= 5) Safe.Note(ex, drawing ? "display" : "action");
            if (failures >= 5) return false;
            menuOpen = false;
            if (drawing)                                        // back to the simplest picture
            {
                settings.Auto = false; settings.View = View.Info; settings.Scene = Scene.Spectrum;
                resting = false; restart = preview = 0; previewAt = -1;
            }
            Notice(T("ERROR - SEE CRASH.TXT|FEHLER - SIEHE CRASH.TXT"));
            return true;
        }

        // It cannot go on: say so and leave in good order.
        public void GiveUp(Exception ex)
        {
            beating = false;
            MessageBox.Show(T("PEAK has to close. What happened is written in crash.txt.|PEAK muss schließen. Was passiert ist, steht in crash.txt.") + "\n\n" + ex.Message, "PEAK");
            Close();
        }

        // ---------- settings ----------
        double keptAt;
        string keptText, freshText;

        // Every few seconds: was something changed, and is it at rest again? Then it goes to the file.
        void KeepSettings(double t)
        {
            if (demo || t - keptAt < 2) return;
            keptAt = t;
            if (menuOpen || closingAt >= 0) return;             // the menu lets you taste things you may not take
            settings.RadioVolume = (int)Math.Round(sound.Volume * 100);
            if (!moving && !resizing) NotePlace();
            string now = settings.Text();
            if (keptText == null) { keptText = freshText = now; return; }
            if (now != freshText) { freshText = now; return; }
            if (now == keptText) return;
            if (settings.Save()) keptText = now;
        }
    }
}
