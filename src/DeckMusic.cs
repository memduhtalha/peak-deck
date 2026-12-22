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
            else if (e.Key == Key.PageDown) PickPreset(settings.EqPreset + 1);
            else if (e.Key == Key.PageUp) PickPreset(settings.EqPreset - 1);
            else if (e.Key == Key.Escape) ToggleEq();
            else return false;
            return true;
        }

    }
}
