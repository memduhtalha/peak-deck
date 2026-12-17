// The radio's own music: songs from the disk with their menu, and the equalizer screen.
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Path = System.IO.Path;

namespace RetroDeck
{
    partial class Deck
    {
        readonly Sound sound = new Sound();
        readonly Jukebox music;
        Track musicTrack;

        // Radio or files: we make the sound ourselves, not another app.
        bool Own { get { return radio.On || music.On; } }

        // ---------- music from the disk ----------
        void MusicOn(bool play)
        {
            if (!music.On)
            {
                CloseList();
                RadioOff();
                music.On = settings.Music = true;
                musicTrack = null;
                Say(T("MY MUSIC|EIGENE MUSIK"));
                music.Outside();
            }
            if (play && !music.Playing && music.Count > 0) { media.Send("hush"); music.Toggle(); }
        }

        void MusicOff()
        {
            if (!music.On) return;
            CloseList();
            music.On = settings.Music = false;
            music.Leave();
            music.Outside();
        }

        void PlaySong(Song song)
        {
            MusicOn(false);
            if (!music.Playing) media.Send("hush");
            music.Play(song);
            musicTrack = null;
        }

        void AddMusic(string[] paths, bool replace)
        {
            if (paths == null || paths.Length == 0) return;
            MusicOn(false);
            bool play = replace || !music.Playing;
            if (play) media.Send("hush");
            music.Add(paths, replace, play, null);
        }

        // File windows stop the display while they are open, so they run after the menu has closed.
        void Later(Action action) { Dispatcher.BeginInvoke(action, System.Windows.Threading.DispatcherPriority.Background); }

        string MusicFolder { get { return Environment.GetFolderPath(Environment.SpecialFolder.MyMusic); } }

        void OpenFolder()
        {
            Later(() => {
                string folder = null;
                try { folder = FolderWindow.Choose(new WindowInteropHelper(this).Handle, T("Play the music in this folder|Musik aus diesem Ordner spielen"), MusicFolder); }
                catch (System.Runtime.InteropServices.COMException) { }
                if (folder != null) AddMusic(new[] { folder }, true);
            });
        }

        void AddFiles()
        {
            Later(() => {
                var d = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Title = T("Add music|Musik hinzufügen"), InitialDirectory = MusicFolder,
                    Filter = T("Music and playlists|Musik und Playlists") + "|*.mp3;*.m4a;*.aac;*.flac;*.wav;*.wma;*.ogg;*.opus;*.mp4;*.m3u;*.m3u8" };
                if (d.ShowDialog(this) == true) AddMusic(d.FileNames, false);
            });
        }

        void SavePlaylist()
        {
            if (music.Count == 0) { Say(T("THE LIST IS EMPTY|LISTE IST LEER")); return; }
            Later(() => {
                try
                {
                    Directory.CreateDirectory(music.Playlists);
                    var d = new Microsoft.Win32.SaveFileDialog { Title = T("Save playlist|Playlist speichern"), InitialDirectory = music.Playlists, DefaultExt = ".m3u8", Filter = "Playlist|*.m3u8", FileName = T("My playlist|Meine Playlist") };
                    if (d.ShowDialog(this) != true) return;
                    music.SavePlaylist(d.FileName);
                    Notice(T("PLAYLIST SAVED|PLAYLIST GESPEICHERT"));
                }
                catch (IOException) { Notice(T("COULD NOT SAVE|SPEICHERN FEHLGESCHLAGEN")); }
                catch (UnauthorizedAccessException) { Notice(T("COULD NOT SAVE|SPEICHERN FEHLGESCHLAGEN")); }
            });
        }

        // The two keys beside play: for our own music, and for the player if it lets us.
        void ToggleShuffle()
        {
            if (radio.On) { Say(T("NOT FOR RADIO|NICHT BEIM RADIO")); return; }
            if (music.On) { ShuffleMusic(); return; }
            var t = Source_;
            if (t == null) return;
            if (!t.CanShuffle) { Say(T("PLAYER CANNOT DO THAT|KANN DER PLAYER NICHT")); return; }
            media.Send(t.Shuffle ? "shuffle:0" : "shuffle:1");
            Say(t.Shuffle ? T("SHUFFLE OFF|ZUFALL AUS") : T("SHUFFLE ON|ZUFALL AN"));
        }

        void NextRepeat()
        {
            if (radio.On) { Say(T("NOT FOR RADIO|NICHT BEIM RADIO")); return; }
            if (music.On) { SetRepeat((music.Repeat + 1) % 3); return; }
            var t = Source_;
            if (t == null) return;
            if (!t.CanRepeat) { Say(T("PLAYER CANNOT DO THAT|KANN DER PLAYER NICHT")); return; }
            int mode = (t.Repeat + 1) % 3;
            media.Send("repeat:" + mode);
            Say(T(RepeatNames[mode]));
        }

        static readonly string[] RepeatNames = { "REPEAT OFF|WIEDERHOLEN AUS", "REPEAT ALL|ALLE WIEDERHOLEN", "REPEAT ONE|EINEN WIEDERHOLEN" };

        void ShuffleMusic()
        {
            music.SetShuffle(!music.Shuffle);
            musicTrack = null;
            Say(music.Shuffle ? T("SHUFFLE ON|ZUFALL AN") : T("SHUFFLE OFF|ZUFALL AUS"));
        }

        void SetRepeat(int mode)
        {
            music.SetRepeat(mode);
            musicTrack = null;
            Say(T(RepeatNames[mode]));
        }

        void ShowSongs()
        {
            MusicOn(false);
            if (!InLib()) ToggleLibrary();
        }

        MenuItem FindMenu()
        {
            var where = Item("F5 searches in|F5 sucht in", false, null);
            for (int i = 0; i < FindNames.Length; i++) { int n = i; where.Items.Add(Pick(FindNames[i], settings.FindIn == i, () => { settings.FindIn = n; settings.Save(); Say(T(FindNames[n]).ToUpperInvariant()); })); }
            return where;
        }

        MenuItem MusicMenu()
        {
            var menu = Item("Music|Musik", music.On, null);
            var song = Item("This song|Dieser Song", false, null);
            song.Items.Add(Item("Words of the song (Y)|Liedtext zum Mitlesen (Y)", InLyrics(), ToggleLyrics));
            song.Items.Add(Item(T("Find this song (F5)|Song suchen (F5)") + ":  " + (settings.FindIn < 0 ? T("asks the first time|fragt beim ersten Mal") : T(FindNames[settings.FindIn])), false, FindSong));
            song.Items.Add(FindMenu());
            song.Items.Add(Flip("Words from lrclib.net (title, artist)|Texte von lrclib.net (Titel, Künstler)", settings.Lyrics, () => { settings.Lyrics = !settings.Lyrics; settings.Save(); }));
            menu.Items.Add(song);
            menu.Items.Add(LikedMenu());
            menu.Items.Add(Item("Queue (L)|Warteliste (L)", settings.View == View.List, ToggleList));
            menu.Items.Add(Item("Recently played (P)|Zuletzt gespielt (P)", InLib(), ToggleLibrary));
            menu.Items.Add(Item("Search for a song (Ctrl+F)|Song suchen (Strg+F)", searching, StartSearch));
            if (diary != null) menu.Items.Add(ReviewMenu());
            menu.Items.Add(new Separator());
            var own = Item(T("My own music|Eigene Musik") + "  " + music.Count, music.On, null);
            own.Items.Add(Item("Play my music|Eigene Musik hören", music.On, () => { if (music.On) { MusicOff(); media.Send("wake"); } else if (music.Count == 0) OpenFolder(); else MusicOn(true); }));
            own.Items.Add(Item("Open a folder ... (O)|Ordner öffnen ... (O)", false, OpenFolder));
            own.Items.Add(Item("Add files ...|Dateien hinzufügen ...", false, AddFiles));
            own.Items.Add(Item(T("Show the songs (L)|Songs anzeigen (L)") + "  " + music.Count, false, ShowSongs));
            var lists = Item("Playlists", false, null);
            lists.Items.Add(Item("Save this list ...|Diese Liste speichern ...", false, SavePlaylist));
            string[] files = new string[0];
            try { if (Directory.Exists(music.Playlists)) files = Directory.GetFiles(music.Playlists, "*.m3u8"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            if (files.Length > 0) lists.Items.Add(new Separator());
            foreach (var f in files.OrderBy(f => f, Natural.Order).Take(40)) { string path = f; lists.Items.Add(Item(Path.GetFileNameWithoutExtension(f).Replace('|', ' ').Replace("_", "__"), false, () => AddMusic(new[] { path }, true))); }
            own.Items.Add(lists);
            own.Items.Add(Item("Empty the list (files stay)|Liste leeren (Dateien bleiben)", false, () => { music.Clear(); selected = firstRow = 0; Say(T("LIST IS EMPTY|LISTE GELEERT")); }));
            menu.Items.Add(own);
            menu.Items.Add(Flip("Shuffle (X)|Zufällige Reihenfolge (X)", music.Shuffle, ShuffleMusic));
            var repeat = Item("Repeat (R)|Wiederholen (R)", music.Repeat > 0, null);
            string[] modes = { "Off|Aus", "All songs|Alle Songs", "This song|Diesen Song" };
            for (int i = 0; i < 3; i++) { int n = i; repeat.Items.Add(Pick(modes[i], music.Repeat == i, () => SetRepeat(n))); }
            menu.Items.Add(repeat);
            return menu;
        }

        // ---------- drag and drop ----------
        void ListenForDrops()
        {
            AllowDrop = true;
            DragEventHandler over = (s, e) => {
                bool good = e.Data.GetDataPresent(DataFormats.FileDrop);
                e.Effects = good ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
                if (good) Say(music.On && music.Playing ? T("DROP = ADD|LOSLASSEN = DAZU") : T("DROP = PLAY|LOSLASSEN = SPIELEN"));
            };
            DragEnter += over;
            DragOver += over;
            Drop += (s, e) => { e.Handled = true; AddMusic(e.Data.GetData(DataFormats.FileDrop) as string[], false); };
        }

        // ---------- equalizer ----------
        int eqAt = 5;                   // the chosen fader
        bool eqDrag;

        double[] Curve() { return settings.EqPreset == Equalizer.Mine ? settings.EqBands : Equalizer.Presets[settings.EqPreset]; }

        void ApplyEq() { sound.Equalize(settings.EqOn ? Curve() : new double[10]); }

        bool InEq() { return settings.View == View.Eq; }

        void ToggleEq()
        {
            if (InEq()) { settings.View = viewBeforeList; tonePage = false; }
            else
            {
                CloseList(); LeaveReview();
                if (!InAlarm()) viewBeforeList = settings.View;
                settings.View = View.Eq;
            }
            eqDrag = false;
            oel.Wipe();
        }

        void PickPreset(int index)
        {
            int count = Equalizer.Names.Length;
            settings.EqPreset = (index + count) % count;
            settings.EqOn = true;
            ApplyEq();
            if (!InEq()) Say("EQ  " + T(Equalizer.Names[settings.EqPreset]).ToUpperInvariant());
        }

        void SwitchEq() { settings.EqOn = !settings.EqOn; ApplyEq(); if (!InEq()) Say(settings.EqOn ? T("EQ ON|EQ AN") : T("EQ OFF|EQ AUS")); }

        void SetBand(int band, double gain)
        {
            if (settings.EqPreset != Equalizer.Mine) Array.Copy(Curve(), settings.EqBands, 10);      // go on from the preset
            settings.EqPreset = Equalizer.Mine;
            settings.EqOn = true;
            settings.EqBands[band] = Math.Max(-Sound.MaxGain, Math.Min(Sound.MaxGain, Math.Round(gain)));
            eqAt = band;
            ApplyEq();
        }

        // x, y in dots of the display
        void EqMouse(double x, double y, bool first)
        {
            if (first && y < Oel.EqTop - 1) { if (x > 214) SwitchEq(); else PickPreset(settings.EqPreset + (x < 128 ? -1 : 1)); return; }
            if (first) { eqDrag = true; eqAt = Oel.EqBand(x); }
            if (eqDrag) SetBand(eqAt, Oel.EqGain(y));
        }

        bool EqKey(KeyEventArgs e)
        {
            if (!InEq() || Keyboard.Modifiers != ModifierKeys.None) return false;
            if (tonePage) return ToneKey(e);
            if (e.Key == Key.Left) eqAt = (eqAt + 9) % 10;
            else if (e.Key == Key.Right) eqAt = (eqAt + 1) % 10;
            else if (e.Key == Key.Up) SetBand(eqAt, Curve()[eqAt] + 1);
            else if (e.Key == Key.Down) SetBand(eqAt, Curve()[eqAt] - 1);
            else if (e.Key == Key.Enter) SwitchEq();
            else if (e.Key == Key.Tab) PickPreset(settings.EqPreset + 1);
            else if (e.Key == Key.Escape) ToggleEq();
            else return false;
            return true;
        }

    }
}
