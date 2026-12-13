// Music from your own disk: a list of songs, filled from folders, files and playlists.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;

namespace RetroDeck
{
    public class Song
    {
        public string Path = "", Title = "", Artist = "";
        public double Length;
        public bool Known;          // its tags were read
        public bool Broken;         // Windows could not play it
    }

    public class SongEntry : LibraryEntry { public Song Song; }

    public class Jukebox
    {
        static readonly string[] Kinds = { ".mp3", ".m4a", ".aac", ".flac", ".wav", ".wma", ".ogg", ".opus", ".mp4" };
        static readonly string[] Lists = { ".m3u", ".m3u8" };
        const int Most = 5000;

        public bool On;
        public volatile QueueState List = new QueueState();
        public volatile string Message;         // short news for the display
        public bool Shuffle;
        public int Repeat;                      // 0 = off, 1 = all, 2 = this song
        public readonly string Playlists;       // folder for saved playlists

        readonly string file;
        readonly Sound sound;
        readonly object gate = new object();
        readonly List<Song> songs = new List<Song>();
        readonly List<Song> order = new List<Song>();       // the way through the list when shuffled
        readonly Random random = new Random();
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        Song current;
        string query;
        volatile bool running = true, playing, opened, changed;
        double resume;                          // where the song goes on when it is opened
        int failures, turn;
        volatile byte[] cover;
        int coverId = -1000000;

        public Jukebox(string folder, Sound sound)
        {
            this.sound = sound;
            file = Path.Combine(folder, "music.txt");
            Playlists = Path.Combine(folder, "playlists");
            int at = -1;
            try
            {
                foreach (var line in File.ReadAllLines(file))
                {
                    var p = line.Split('\t');
                    if (p.Length < 2) continue;
                    if (p[0] == "shuffle") Shuffle = p[1] == "1";
                    if (p[0] == "repeat") int.TryParse(p[1], out Repeat);
                    if (p[0] == "at") int.TryParse(p[1], out at);
                    if (p[0] == "position") double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out resume);
                    if (p[0] == "song" && p.Length >= 5)
                    {
                        var s = new Song { Path = p[1], Title = p[2], Artist = p[3] };
                        double.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out s.Length);
                        s.Known = s.Length > 0;
                        songs.Add(s);
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Repeat = Math.Max(0, Math.Min(2, Repeat));
            if (at >= 0 && at < songs.Count) current = songs[at]; else { current = songs.FirstOrDefault(); resume = 0; }
            Mix();
            Rebuild();
        }

        public void Start()
        {
            var t = new Thread(ReadTags);
            t.IsBackground = true;
            t.Start();
            LoadCover();
        }

        public void Close()
        {
            running = false;
            wake.Set();
            Remember();
            Save();
        }

        public void Save()
        {
            var lines = new List<string> { "shuffle\t" + (Shuffle ? 1 : 0), "repeat\t" + Repeat };
            lock (gate)
            {
                lines.Add("at\t" + songs.IndexOf(current));
                lines.Add("position\t" + resume.ToString("0.0", CultureInfo.InvariantCulture));
                lines.AddRange(songs.Select(s => string.Join("\t", new[] { "song", s.Path, Flat(s.Title), Flat(s.Artist), s.Length.ToString("0.0", CultureInfo.InvariantCulture) })));
            }
            try { File.WriteAllLines(file, lines); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        static string Flat(string text) { return text.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }

        // ---------- filling the list ----------
        public int Count { get { lock (gate) return songs.Count; } }
        public bool Playing { get { return playing; } }

        // replace = a new list, otherwise the songs come to the end. Looks through folders in the background.
        public void Add(string[] paths, bool replace, bool play, Action ready)
        {
            Message = "READING ...|LESE ...";
            ThreadPool.QueueUserWorkItem(x => {
                var found = new List<Song>();
                try { foreach (var p in paths) Collect(p, found, 0); }
                catch (Exception) { }
                if (found.Count == 0) { Message = "NO MUSIC FOUND|KEINE MUSIK GEFUNDEN"; return; }
                Song first;
                int added = 0;
                lock (gate)
                {
                    if (replace) songs.Clear();
                    var known = new Dictionary<string, Song>(StringComparer.OrdinalIgnoreCase);
                    foreach (var s in songs) known[s.Path] = s;
                    first = null;
                    foreach (var s in found)
                    {
                        Song there;
                        if (!known.TryGetValue(s.Path, out there))
                        {
                            if (songs.Count >= Most) break;
                            known[s.Path] = there = s;
                            songs.Add(s);
                            added++;
                        }
                        if (first == null) first = there;
                    }
                    Mix();
                }
                Rebuild();
                wake.Set();
                Message = added == 1 ? "1 SONG ADDED|1 SONG DAZU" : added + " SONGS ADDED|" + added + " SONGS DAZU";
                if (play && first != null) { if (Shuffle && found.Count > 1) first = found[random.Next(found.Count)]; Play(first); }
                else if (current == null) { current = first; LoadCover(); }
                Save();
                if (ready != null) ready();
            });
        }

        static void Collect(string path, List<Song> to, int depth)
        {
            if (to.Count >= Most) return;
            if (Directory.Exists(path))
            {
                if (depth > 12) return;
                string[] files, folders;
                try { files = Directory.GetFiles(path); folders = Directory.GetDirectories(path); }
                catch (UnauthorizedAccessException) { return; }
                catch (IOException) { return; }
                foreach (var f in files.OrderBy(f => f, Natural.Order)) if (IsMusic(f)) to.Add(Named(f));
                foreach (var d in folders.OrderBy(f => f, Natural.Order))
                    if ((File.GetAttributes(d) & System.IO.FileAttributes.ReparsePoint) == 0) Collect(d, to, depth + 1);
            }
            else if (Lists.Contains(Path.GetExtension(path).ToLowerInvariant())) to.AddRange(ReadPlaylist(path));
            else if (IsMusic(path) && File.Exists(path)) to.Add(Named(Path.GetFullPath(path)));
        }

        public static bool IsMusic(string path) { return Kinds.Contains(Path.GetExtension(path).ToLowerInvariant()); }

        // Until the tags are read: "03 - Artist - Title.mp3"
        static Song Named(string path)
        {
            var s = new Song { Path = path, Title = Path.GetFileNameWithoutExtension(path) };
            Split(s);
            return s;
        }

        static void Split(Song s)
        {
            string name = s.Title.Replace('_', ' ').Trim();
            int digits = 0;
            while (digits < name.Length && digits < 3 && char.IsDigit(name[digits])) digits++;
            string rest = digits == 0 ? name : name.Substring(digits).TrimStart();
            if (digits > 0 && rest.Length > 1 && (rest[0] == '-' || rest[0] == '.')) name = rest.Substring(1).Trim();
            int cut = name.IndexOf(" - ", StringComparison.Ordinal);
            if (cut > 0) { s.Artist = name.Substring(0, cut).Trim(); name = name.Substring(cut + 3).Trim(); }
            if (name.Length > 0) s.Title = name;
        }

        public static List<Song> ReadPlaylist(string path)
        {
            var result = new List<Song>();
            string folder = Path.GetDirectoryName(Path.GetFullPath(path));
            foreach (var raw in Radio.Letters(File.ReadAllBytes(path), CultureInfo.CurrentCulture.TwoLetterISOLanguageName.ToUpperInvariant()).TrimStart('﻿').Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#' || Radio.IsWeb(line)) continue;
                try
                {
                    string full = Path.GetFullPath(Path.Combine(folder, line));
                    if (IsMusic(full) && File.Exists(full)) result.Add(Named(full));
                }
                catch (ArgumentException) { }
                catch (NotSupportedException) { }
                catch (PathTooLongException) { }
            }
            return result;
        }

        public void SavePlaylist(string path)
        {
            var lines = new List<string> { "#EXTM3U" };
            lock (gate)
                foreach (var s in songs)
                {
                    lines.Add("#EXTINF:" + (int)Math.Round(s.Length) + "," + (s.Artist.Length > 0 ? Flat(s.Artist) + " - " : "") + Flat(s.Title));
                    lines.Add(s.Path);
                }
            File.WriteAllLines(path, lines, new UTF8Encoding(false));
        }

        // The song leaves the list; the file stays.
        public void Remove(Song song)
        {
            lock (gate)
            {
                int at = songs.IndexOf(song);
                if (at < 0) return;
                bool was = song == current;
                songs.RemoveAt(at);
                order.Remove(song);
                if (was)
                {
                    bool go = playing;
                    Halt();
                    current = songs.Count == 0 ? null : songs[Math.Min(at, songs.Count - 1)];
                    if (go && current != null) Play(current); else LoadCover();
                }
            }
            Rebuild();
            Save();
        }

        public void Clear()
        {
            lock (gate) { Halt(); songs.Clear(); order.Clear(); current = null; cover = null; coverId--; }
            Rebuild();
            Save();
        }

        void Halt() { playing = opened = false; resume = 0; sound.Stop(); }

        // ---------- the list on the display ----------
        public void Find(string text) { query = string.IsNullOrWhiteSpace(text) ? null : text.Trim(); Rebuild(); }
        public string Query { get { return query; } }

        void Rebuild()
        {
            var state = new QueueState { App = Mode(), Status = query != null ? "NO RESULTS|KEINE TREFFER" : "DRAG MUSIC HERE|MUSIK HIERHER ZIEHEN" };
            string wish = query;
            var words = wish == null ? null : Radio.Fold(wish).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            lock (gate)
                foreach (var s in songs)
                    if (words == null || words.All(Radio.Fold(s.Title + " " + s.Artist + " " + Path.GetFileName(s.Path)).Contains))
                        state.Entries.Add(new SongEntry { Title = s.Title, Artist = s.Artist, Song = s, Source = "file" });
            if (wish == query) List = state;
        }

        string Mode() { return (Shuffle ? Lang.T("SHUFFLE|ZUFALL") + "  " : "") + (Repeat == 1 ? Lang.T("REPEAT ALL|ALLE WIEDERHOLEN") : Repeat == 2 ? Lang.T("REPEAT ONE|EINEN WIEDERHOLEN") : ""); }

        // Where the song that plays stands in the shown list.
        public int Row() { var now = current; return Math.Max(0, List.Entries.FindIndex(e => ((SongEntry)e).Song == now)); }

        // For the phone: the songs with these words, without touching the list on the display.
        public List<Song> Look(string words, int most)
        {
            words = Radio.Fold(words ?? "");
            lock (gate) return songs.Where(s => !s.Broken && (words.Length == 0 || Radio.Fold(s.Title + " " + s.Artist).Contains(words))).Take(most).ToList();
        }

        public string PathNow { get { var s = current; return s == null ? null : s.Path; } }

        public Song SongLike(string title, string artist)
        {
            title = Diary.Same(title); artist = Diary.Same(artist);
            lock (gate) return songs.FirstOrDefault(s => !s.Broken && Diary.Same(s.Title) == title && Diary.Same(s.Artist) == artist);
        }

        public bool IsCurrent(Song s) { return s == current; }

        public void SetShuffle(bool on) { Shuffle = on; lock (gate) Mix(); Rebuild(); Save(); }
        public void SetRepeat(int mode) { Repeat = mode; Rebuild(); Save(); }

        // A new random order that begins with the current song.
        void Mix()
        {
            order.Clear();
            order.AddRange(songs);
            if (!Shuffle) return;
            for (int i = order.Count - 1; i > 0; i--) { int j = random.Next(i + 1); var s = order[i]; order[i] = order[j]; order[j] = s; }
            if (current != null && order.Remove(current)) order.Insert(0, current);
        }

        // ---------- playing ----------
        public double Cross;                    // seconds in which one song becomes the next, 0 = one after the other

        public void Play(Song song) { Play(song, 0); }

        void Play(Song song, double over)
        {
            if (song == null) return;
            bool other = song != current;
            current = song;
            if (other) { resume = 0; cover = null; coverId--; LoadCover(); }
            playing = opened = true;
            int mine = Interlocked.Increment(ref turn);
            sound.About = song.Path;
            sound.Open(song.Path, false, resume, true, () => { if (mine == turn) Ended(); }, () => { if (mine == turn) Failed(song); }, over > 0 ? Sound.Change.Cross : Sound.Change.Hard, over);
            Outside();
        }

        public void Toggle()
        {
            if (current == null) return;
            if (!playing)
            {
                playing = true;
                if (opened) { sound.Resume(); Outside(); } else { failures = 0; Play(current); }
            }
            else { playing = false; sound.Pause(); Outside(); }
        }

        // Another source takes over: let go of the file, but remember the place.
        public void Leave()
        {
            Remember();
            playing = opened = false;
            Interlocked.Increment(ref turn);
            sound.Stop();
            Save();
        }

        void Remember() { if (opened && sound.Sounding) resume = Math.Max(0, sound.Position); }

        void Ended()
        {
            failures = 0;
            resume = 0;
            if (Repeat == 2) { Play(current); return; }
            var next = Neighbour(1);
            if (next != null) { Play(next); return; }
            // the end of the list: wait at its beginning
            playing = opened = false;
            Interlocked.Increment(ref turn);
            sound.Stop();
            lock (gate) { Mix(); current = order.FirstOrDefault(); }
            cover = null; coverId--;
            LoadCover();
            Outside();
        }

        void Failed(Song song)
        {
            song.Broken = true;
            playing = opened = false;
            Message = File.Exists(song.Path) ? "CANNOT PLAY THIS FILE|DATEI NICHT ABSPIELBAR" : "FILE IS GONE|DATEI FEHLT";
            if (++failures >= Math.Min(Count, 20)) { Outside(); return; }
            var next = Neighbour(1);
            if (next != null && next != song) Play(next); else Outside();
        }

        Song Neighbour(int step)
        {
            lock (gate)
            {
                if (order.Count == 0) return null;
                int at = order.IndexOf(current) + step;
                if (at >= 0 && at < order.Count) return order[at];
                if (Repeat != 1) return null;
                if (Shuffle && at >= order.Count) { Mix(); return order[order.Count > 1 ? 1 : 0]; }
                return order[(at + order.Count) % order.Count];
            }
        }

        // false = there is no such song
        public bool Skip(int step)
        {
            if (current == null) return false;
            if (step < 0 && Now() > 3) { SeekTo(0); return true; }
            var next = Neighbour(step);
            if (next == null) { if (step < 0) { SeekTo(0); return true; } return false; }
            failures = 0;
            if (playing) Play(next);
            else
            {
                // paused: only show the other song
                Halt();
                current = next; cover = null; coverId--;
                LoadCover();
                Outside();
            }
            return true;
        }

        public void SeekTo(double seconds)
        {
            if (opened) sound.Seek(seconds); else resume = Math.Max(0, seconds);
        }

        double Now()
        {
            double at = opened && sound.Sounding ? sound.Position : -1;
            return at >= 0 ? at : resume;
        }

        // Near the end of a song the next one begins.
        void FollowEnd()
        {
            double over = Cross;
            if (over <= 0 || Repeat == 2 || !playing || !opened || !sound.Sounding || sound.Waiting || sound.Carrying) return;
            double length = sound.Length, left = length - sound.Position;
            if (length < over * 3 || left > over + 0.3 || left < 0.6) return;
            var next = Neighbour(1);
            if (next == null || next == current || next.Broken) return;
            resume = 0; failures = 0;
            Play(next, Math.Min(over, left - 0.2));
        }

        // What the display shows while our own music is the source.
        public Track Track()
        {
            FollowEnd();
            var s = current;
            var t = new Track { Source = Lang.T("MY MUSIC|EIGENE MUSIK"), AppId = Radio.Own, Cover = cover, CoverId = coverId };
            t.CanShuffle = t.CanRepeat = true; t.Shuffle = Shuffle; t.Repeat = Repeat;
            if (s == null)
            {
                t.Title = Lang.T("Drag music onto the radio|Zieh Musik auf das Radio");
                t.Artist = Lang.T("or press O for a folder|oder drück O für einen Ordner");
                return t;
            }
            t.Title = s.Title;
            t.Artist = s.Artist;
            t.Playing = playing && (sound.Sounding || sound.Carrying);
            t.Position = Now();
            double length = opened ? sound.Length : 0;
            t.Length = length > 0 ? length : s.Length;
            t.PrevEnabled = true;
            lock (gate) t.NextEnabled = order.Count > 0 && (Repeat == 1 || order[order.Count - 1] != s);
            if (changed) { changed = false; Outside(); }
            return t;
        }

        public void Outside()
        {
            var s = current;
            sound.Show(On && s != null, s == null ? "" : s.Title, s == null ? "" : s.Artist, playing);
        }

        // ---------- tags and covers ----------
        void ReadTags()
        {
            while (running)
            {
                Song next;
                lock (gate) next = current != null && !current.Known ? current : songs.FirstOrDefault(s => !s.Known);
                if (next == null) { wake.WaitOne(5000); continue; }
                int count = 0;
                var shown = System.Diagnostics.Stopwatch.StartNew();
                while (running && next != null)
                {
                    try
                    {
                        var f = Sound.Wait(StorageFile.GetFileFromPathAsync(next.Path), null, 5000);
                        var tags = Sound.Wait(f.Properties.GetMusicPropertiesAsync(), null, 5000);
                        string title = (tags.Title ?? "").Trim(), artist = (tags.Artist ?? "").Trim();
                        if (title.Length > 0) { next.Title = title; next.Artist = artist; }
                        else if (artist.Length > 0) next.Artist = artist;
                        next.Length = tags.Duration.TotalSeconds;
                    }
                    catch (Exception) { }
                    next.Known = true;
                    count++;
                    if (next == current) changed = true;
                    if (shown.ElapsedMilliseconds > 700) { shown.Restart(); Rebuild(); }
                    lock (gate) next = current != null && !current.Known ? current : songs.FirstOrDefault(s => !s.Known);
                }
                if (count > 0 && running) { Rebuild(); Save(); }
            }
        }

        void LoadCover()
        {
            var song = current;
            if (song == null) return;
            ThreadPool.QueueUserWorkItem(x => {
                byte[] bytes = null;
                try { bytes = CoverOf(song.Path); } catch (Exception) { }
                if (song == current && bytes != null) { cover = bytes; coverId--; }
            });
        }

        // The picture inside the file, otherwise one that lies beside it.
        public static byte[] CoverOf(string path)
        {
            var f = Sound.Wait(StorageFile.GetFileFromPathAsync(path), null, 5000);
            using (var thumb = Sound.Wait(f.GetThumbnailAsync(ThumbnailMode.MusicView, 300), null, 5000))
                if (thumb != null && thumb.Type == ThumbnailType.Image && thumb.Size > 0)
                    using (var reader = new DataReader(thumb.GetInputStreamAt(0)))
                    {
                        uint size = (uint)Math.Min(thumb.Size, 8000000UL);
                        var load = reader.LoadAsync(size);
                        Sound.Wait<uint>(load, null, 5000);
                        var bytes = new byte[size];
                        reader.ReadBytes(bytes);
                        return bytes;
                    }
            string folder = Path.GetDirectoryName(path);
            foreach (var name in new[] { "cover", "folder", "front", "album" })
                foreach (var kind in new[] { ".jpg", ".jpeg", ".png" })
                {
                    var beside = new FileInfo(Path.Combine(folder, name + kind));
                    if (beside.Exists && beside.Length < 8000000) return File.ReadAllBytes(beside.FullName);
                }
            return null;
        }
    }

    // "Track 2" before "Track 10", like the Explorer.
    class Natural : IComparer<string>
    {
        public static readonly Natural Order = new Natural();
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int StrCmpLogicalW(string a, string b);
        public int Compare(string a, string b) { return StrCmpLogicalW(a, b); }
    }

    // The folder window of Windows.
    static class FolderWindow
    {
        [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")] class Dialog { }

        [ComImport, Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileDialog
        {
            [PreserveSig] int Show(IntPtr owner);
            void SetFileTypes(uint count, IntPtr types);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IntPtr events, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint options);
            void GetOptions(out uint options);
            void SetDefaultFolder(IShellItem folder);
            void SetFolder(IShellItem folder);
            void GetFolder(out IShellItem folder);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void GetResult(out IShellItem item);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr context, ref Guid handler, ref Guid iid, out IntPtr result);
            void GetParent(out IShellItem parent);
            void GetDisplayName(uint form, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr context, ref Guid iid, out IShellItem item);

        // null = cancelled
        public static string Choose(IntPtr owner, string title, string start)
        {
            var dialog = (IFileDialog)new Dialog();
            uint options;
            dialog.GetOptions(out options);
            dialog.SetOptions(options | 0x20 | 0x40);       // folders, and only real ones
            dialog.SetTitle(title);
            try
            {
                var iid = typeof(IShellItem).GUID;
                IShellItem folder;
                SHCreateItemFromParsingName(start, IntPtr.Zero, ref iid, out folder);
                dialog.SetDefaultFolder(folder);
            }
            catch (Exception) { }
            if (dialog.Show(owner) != 0) return null;
            IShellItem chosen;
            dialog.GetResult(out chosen);
            string path;
            chosen.GetDisplayName(0x80058000, out path);
            return path;
        }
    }
}
