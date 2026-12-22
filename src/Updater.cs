// Looks on GitHub for a newer release and puts it in place of this one. The portable version takes the ready
// program of the release; who has the sources next to it gets the new sources and builds them.
// Only published releases count, so unfinished work on the main branch never reaches anybody.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace RetroDeck
{
    class Updater
    {
        // "account/repository" on GitHub. Empty: the player never goes online for updates.
        public const string Repository = "memduhtalha/peak-deck";
        const int Limit = 40 * 1024 * 1024;

        readonly string folder, repository;
        public readonly Version Current;
        public Func<string, byte[]> Fetch = Download;

        public Updater(string folder, Version current, string repository)
        {
            this.folder = folder;
            this.repository = repository;
            Current = current;
        }

        public static Version Embedded()
        {
            using (var stream = typeof(Updater).Assembly.GetManifestResourceStream("version.txt"))
            using (var reader = new StreamReader(stream)) return new Version(reader.ReadToEnd().Trim());
        }

        public bool Configured { get { return Regex.IsMatch(repository, @"^[A-Za-z0-9_.\-]+/[A-Za-z0-9_.\-]+$"); } }

        // A git checkout belongs to whoever works on it: never overwrite it.
        public bool IsCheckout { get { return Directory.Exists(Path.Combine(folder, ".git")); } }

        // Only the program, without its sources.
        public bool IsPortable { get { return !Directory.Exists(Path.Combine(folder, "src")); } }

        static readonly string[] Papers = { "VERSION", "LICENSE", "LICENSE-DESIGN.md", "NAME.md", "README.txt", "LIESMICH.txt" };

        // Tag of the latest release if it is newer than this program, else null.
        public string NewerTag()
        {
            string json;
            try { json = Encoding.UTF8.GetString(Fetch("https://api.github.com/repos/" + repository + "/releases/latest")); }
            catch (WebException ex)
            {
                var answer = ex.Response as HttpWebResponse;
                if (answer != null && answer.StatusCode == HttpStatusCode.NotFound) return null;     // no release yet
                throw;
            }
            var m = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"(v?(\\d+(\\.\\d+){1,3}))\"");
            return m.Success && new Version(m.Groups[2].Value) > Current ? m.Groups[1].Value : null;
        }

        // The ready program of a release, checked against the sum GitHub keeps of it. Null = the release has none.
        byte[] Ready(string tag)
        {
            var json = (Dictionary<string, object>)new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 8000000 }.DeserializeObject(
                Encoding.UTF8.GetString(Fetch("https://api.github.com/repos/" + repository + "/releases/tags/" + tag)));
            object list;
            if (!json.TryGetValue("assets", out list) || !(list is object[])) return null;
            string name = "PEAK-" + tag.TrimStart('v') + "-portable.zip";
            foreach (var asset in ((object[])list).OfType<Dictionary<string, object>>())
            {
                object called, sum;
                if (!asset.TryGetValue("name", out called) || !name.Equals(called as string, StringComparison.OrdinalIgnoreCase)) continue;
                var data = Fetch("https://github.com/" + repository + "/releases/download/" + tag + "/" + name);
                string want = asset.TryGetValue("digest", out sum) ? sum as string : null;
                if (want != null && want.StartsWith("sha256:", StringComparison.Ordinal))
                    using (var sha = System.Security.Cryptography.SHA256.Create())
                        if (!BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").Equals(want.Substring(7), StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The download is damaged");
                return data;
            }
            return null;
        }

        // Download, unpack and build in a temporary folder first. The program folder is only
        // touched when the new version has been built without errors.
        public void Install(string tag)
        {
            string work = Path.Combine(Path.GetTempPath(), "PeakDeck-update-" + Guid.NewGuid().ToString("N"));
            string fresh = Path.Combine(work, "new");
            // a folder that cannot be written is found out before the download, not after it
            string trial = Path.Combine(folder, "update.tmp");
            try { File.WriteAllText(trial, ""); File.Delete(trial); }
            catch (IOException ex) { throw new UnauthorizedAccessException("The folder is locked", ex); }
            try
            {
                var ready = IsPortable ? Ready(tag) : null;
                Unpack(ready ?? Fetch("https://github.com/" + repository + "/archive/refs/tags/" + tag + ".zip"), fresh);
                var version = Path.Combine(fresh, "VERSION");
                // a release whose VERSION does not match its tag would be installed again and again
                if (!File.Exists(version) || new Version(File.ReadAllText(version).Trim()) != new Version(tag.TrimStart('v')))
                    throw new InvalidDataException("VERSION does not match the release " + tag);
                if (ready == null) Build(fresh);
                else if (!File.Exists(Path.Combine(fresh, "PeakDeck.exe"))) throw new InvalidDataException("No program in the release " + tag);
                Apply(fresh, Path.Combine(work, "backup"));
            }
            finally
            {
                try { if (Directory.Exists(work)) Directory.Delete(work, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        // GitHub puts everything into one top folder; strip it and refuse paths that leave the target.
        static void Unpack(byte[] zip, string target)
        {
            string root = Path.GetFullPath(target) + Path.DirectorySeparatorChar;
            using (var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read))
                foreach (var entry in archive.Entries)
                {
                    int slash = entry.FullName.IndexOf('/');
                    if (slash < 0 || entry.FullName.EndsWith("/")) continue;
                    string path = Path.GetFullPath(Path.Combine(root, entry.FullName.Substring(slash + 1)));
                    if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Bad path in the archive");
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    using (var from = entry.Open())
                    using (var to = File.Create(path)) from.CopyTo(to);
                }
        }

        static void Build(string source)
        {
            var start = new ProcessStartInfo("cmd.exe", "/d /c \".\\Start.bat build < nul\"") { WorkingDirectory = source, UseShellExecute = false, CreateNoWindow = true };
            using (var build = Process.Start(start))
            {
                if (!build.WaitForExit(180000)) { build.Kill(); throw new TimeoutException("The build takes too long"); }
                if (build.ExitCode != 0 || !File.Exists(Path.Combine(source, "PeakDeck.exe"))) throw new InvalidDataException("The new version does not build");
            }
        }

        static IEnumerable<string> FilesIn(string root)
        {
            return Directory.GetFiles(root, "*", SearchOption.AllDirectories).Select(f => f.Substring(root.Length + 1));
        }

        // Settings and downloaded clips stay. A running program can be renamed but not overwritten.
        void Apply(string fresh, string backup)
        {
            var files = FilesIn(fresh).Where(f => !f.Equals("settings.ini", StringComparison.OrdinalIgnoreCase)
                && !f.StartsWith("clips\\", StringComparison.OrdinalIgnoreCase) && !f.Equals("PeakDeck.exe", StringComparison.OrdinalIgnoreCase)
                && (!IsPortable || Papers.Contains(f, StringComparer.OrdinalIgnoreCase))).ToList();
            // old source files would be compiled along with the new ones by Start.bat
            var stale = new List<string>();
            string sources = Path.Combine(folder, "src");
            if (Directory.Exists(sources))
                stale.AddRange(Directory.GetFiles(sources, "*.cs").Select(f => "src\\" + Path.GetFileName(f)).Where(f => !files.Contains(f, StringComparer.OrdinalIgnoreCase)));

            string exe = Path.Combine(folder, "PeakDeck.exe"), old = Path.Combine(folder, "PeakDeck.old" + DateTime.Now.Ticks + ".exe");
            var added = new List<string>();
            var saved = new List<string>();
            bool moved = false, wasBackground = Thread.CurrentThread.IsBackground;
            Thread.CurrentThread.IsBackground = false;          // closing the window must not cut this off
            try
            {
                foreach (var f in files.Concat(stale))
                {
                    string target = Path.Combine(folder, f);
                    if (!File.Exists(target)) { added.Add(f); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(backup, f)));
                    File.Copy(target, Path.Combine(backup, f));
                    saved.Add(f);
                }
                foreach (var f in files)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, f)));
                    File.Copy(Path.Combine(fresh, f), Path.Combine(folder, f), true);
                }
                foreach (var f in stale) File.Delete(Path.Combine(folder, f));
                if (File.Exists(exe)) { File.Move(exe, old); moved = true; }
                File.Copy(Path.Combine(fresh, "PeakDeck.exe"), exe);
            }
            catch
            {
                // put everything back the way it was
                foreach (var f in saved) try { File.Copy(Path.Combine(backup, f), Path.Combine(folder, f), true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                foreach (var f in added) try { File.Delete(Path.Combine(folder, f)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                if (moved)
                {
                    // a virus scanner may still hold the new program: ask again, then put it aside; the old one must come back
                    for (int i = 0; i < 20 && File.Exists(exe); i++) try { File.Delete(exe); } catch (IOException) { Thread.Sleep(150); } catch (UnauthorizedAccessException) { Thread.Sleep(150); }
                    if (File.Exists(exe)) File.Move(exe, Path.Combine(folder, "PeakDeck.old" + DateTime.Now.Ticks + ".exe"));
                    File.Move(old, exe);
                }
                throw;
            }
            finally { Thread.CurrentThread.IsBackground = wasBackground; }
        }

        // Remove the programs replaced by earlier updates.
        public void CleanUp()
        {
            foreach (var old in Directory.GetFiles(folder, "PeakDeck.old*.exe"))
                try { File.Delete(old); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
        }

        static byte[] Download(string url)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;      // TLS 1.2
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "PeakDeck";
            request.Timeout = request.ReadWriteTimeout = 20000;
            using (var response = request.GetResponse())
            using (var stream = response.GetResponseStream())
            {
                if (response.ResponseUri.Scheme != Uri.UriSchemeHttps) throw new InvalidDataException("Insecure connection");
                var data = new MemoryStream();
                var buffer = new byte[65536];
                int n;
                while ((n = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    data.Write(buffer, 0, n);
                    if (data.Length > Limit) throw new InvalidDataException("Download too large");
                }
                return data.ToArray();
            }
        }
    }
}
