// Everything the menu holds. Six groups to do something now, and one, the last, for what is set once and stays.
// Each entry can carry a line that explains it and other words it is found by (see MenuFind.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Controls;

namespace RetroDeck
{
    partial class Deck
    {
        static readonly object InRow = new object();            // a few values: shown and changed in the line itself, Enter shows them all

        List<MenuItem> MenuTree()
        {
            var tree = new List<MenuItem> { NowMenu(), RadioMenu(), MusicMenu(), SoundMenu(), PictureMenu(), TimeMenu(), SettingsMenu() };
            return tree;
        }

        MenuItem Row(MenuItem folder) { folder.Tag = InRow; return folder; }

        MenuItem Folder(string text, params MenuItem[] items)
        {
            var m = Item(text, false, null);
            foreach (var i in items) if (i != null) m.Items.Add(i);
            return m;
        }

        static string AsHeader(string name) { return name.Replace('|', ' ').Replace("_", "__"); }

        void Keep(Action change) { change(); if (!demo) settings.Save(); }

        string MenuState(int category)
        {
            if (category == 0) return T("What you need most|Was du am meisten brauchst");
            if (category == 1) return radio.On && radio.Station != null ? radio.Station.Name : T("Stations, countries, world trip|Sender, Länder, Weltreise");
            var now = Source_;
            if (category == 2) return now != null && !radio.On && !string.IsNullOrEmpty(now.Title) ? now.Artist + " - " + now.Title : music.Count > 0 ? music.Count + " Songs" : T("Songs, words, charts|Songs, Liedtext, Charts");
            if (category == 3) return settings.EqOn ? "Equalizer: " + T(Equalizer.Names[settings.EqPreset]) : T("Equalizer, bass, space|Equalizer, Bass, Raumklang");
            if (category == 4) return T("Animation, color, housing|Animation, Farbe, Gehäuse");
            if (category == 5) return AlarmWaits ? T("Alarm |Wecker ") + Alarm.Time(settings.AlarmTime) : T("Clock, alarm, weather|Uhr, Wecker, Wetter");
            return T("Language, window, keys, phone|Sprache, Fenster, Tasten, Handy");
        }

        // ---------- 1: now ----------
        MenuItem NowMenu()
        {
            return Folder("Now|Jetzt",
                FindStation(), KeepStation(), Words(), KeepSong(), SourceMenu(),
                SetAlarm(), SleepMenu(), ShowWeather(), Trip(), ConnectPhone(), MiniMode(), HelpEntry(),
                Note(Item("Power off|Ausschalten", false, PowerOff), "Switches PEAK off|Schaltet PEAK aus", "beenden schließen aus exit quit close"));
        }

        MenuItem FindStation() { return Note(Item("Find a station|Sender suchen", false, () => { if (!radio.On) RadioOn(false); StartSearch(); }), "Type its name or a kind of music|Name oder Musikrichtung eintippen", "radio station search"); }
        MenuItem KeepStation() { var m = Note(Flip("Keep this station (F)|Diesen Sender merken (F)", radio.On && radio.IsFavorite(radio.Station), ToggleFavorite), "It goes into My stations|Kommt in Meine Sender", "favorit favorite speichern save stern"); m.IsEnabled = radio.On && radio.Station != null; return m; }
        MenuItem Words() { return Note(Item("Words of the song (Y)|Liedtext mitlesen (Y)", InLyrics(), ToggleLyrics), "The words run with the song|Der Text läuft mit dem Song mit", "lyrics karaoke text singen songtext"); }
        MenuItem KeepSong() { var now = SongNow(); return Note(Flip("Remember this song|Diesen Song merken", now != null && Likes.Any(l => l.Is(now.Artist, now.Title)), ToggleLike), "Like the heart key|Wie die Herz-Taste", "herz like favorit heart speichern"); }
        MenuItem Trip() { return Note(Item("World trip|Weltreise", InTrip(), ToggleTrip), "Turn the globe, hear a far station|Kugel drehen, ferne Sender hören", "globus erde reise pass globe travel passport länder"); }
        MenuItem ShowWeather() { return Note(Item("Show the weather|Wetter zeigen", InWeather(), ToggleWeather), "Today, the next hours, the week|Heute, nächste Stunden, Woche", "regen temperatur rain vorhersage forecast"); }
        MenuItem SetAlarm() { return Note(Item("Set the alarm|Wecker stellen", InAlarm(), () => { if (!InAlarm()) ToggleAlarmScreen(); }), "Time, days and what wakes you|Uhrzeit, Tage und womit", "alarm aufwachen aufstehen wake"); }
        MenuItem ConnectPhone() { return Note(Item("Connect a phone|Handy verbinden", InPhone(), TogglePhone), "Scan a code, no app needed|Code scannen, ohne App", "fernbedienung qr telefon iphone android remote smartphone"); }
        MenuItem MiniMode() { return Note(Item("Mini mode (K)|Mini-Modus (K)", settings.Mini, ToggleMini), "Only the display, small|Nur das Display, ganz klein", "klein player kompakt small"); }
        MenuItem HelpEntry() { return Note(Item("Help: keys and buttons|Hilfe: Tasten und Knöpfe", InHelp(), ToggleHelp), "What every key does|Was jede Taste macht", "tastatur shortcut hotkey anleitung keyboard erklärung"); }

        MenuItem SourceMenu()
        {
            var m = Folder("Source|Quelle",
                Pick("Radio", radio.On, () => RadioOn(true)),
                Pick("My own music|Eigene Musik", music.On, () => { if (music.Count == 0) OpenFolder(); else MusicOn(true); }),
                Pick("Music app (Spotify, Apple Music)|Musik-App (Spotify, Apple Music)", !Own, () => { if (radio.On) RadioOff(); if (music.On) MusicOff(); media.Send("wake"); }));
            return Note(m, "What PEAK plays, like the SRC key|Was PEAK spielt, wie die Taste SRC", "source spotify apple music app wechseln src");
        }

        MenuItem SleepMenu()
        {
            var menu = Item("Sleep timer|Sleep-Timer", false, null);
            menu.Items.Add(Pick("Off|Aus", sleepAt < 0, () => SetSleep(0)));
            foreach (int m in SleepSteps) { int n = m; menu.Items.Add(Pick(n + T(" minutes| Minuten"), sleepAt >= 0 && sleepStep >= 0 && SleepSteps[sleepStep] == n, () => SetSleep(n))); }
            return Note(Row(menu), "Then the music fades away|Danach wird die Musik leise und aus", "einschlafen timer schlafen ausschalten nach");
        }

        // ---------- 2: radio ----------
        MenuItem RadioMenu()
        {
            var menu = Folder("Radio",
                Note(Flip("Listen to the radio|Radio hören", radio.On, () => { if (radio.On) { RadioOff(); media.Send("wake"); } else RadioOn(true); }), "Switches the radio on and off|Schaltet das Radio an und aus", "einschalten internetradio"));
            var mine = Loose(Note(Item("My stations|Meine Sender", false, null), "The stations you kept|Die Sender, die du gemerkt hast", "favoriten favorites"));
            foreach (var one in radio.Mine().Take(40)) { var s = one; mine.Items.Add(Item(AsHeader(s.Name), radio.On && radio.Station != null && radio.Station.Url == s.Url, () => { radio.Remember(true); Tune(s); })); }
            mine.IsEnabled = mine.Items.Count > 0;
            menu.Items.Add(mine);
            var keys = Loose(Note(Item("Station keys 1-6|Sendertasten 1-6", false, null), "Also with Ctrl+1 to 6|Auch mit Strg+1 bis 6", "speicher preset"));
            var put = Note(Item("Put this station on a key|Sender auf Taste legen", false, null), "Six keys, as in a real car|Sechs Tasten wie im echten Auto", "speichern preset belegen sendertaste");
            for (int i = 0; i < radio.Buttons.Length; i++)
            {
                int n = i;
                var s = radio.Buttons[i];
                string name = s == null ? T("free|frei") : AsHeader(s.Name);
                keys.Items.Add(Item((n + 1) + "   " + name, radio.On && s != null && radio.Station != null && radio.Station.Url == s.Url, () => TuneButton(n)));
                put.Items.Add(Item(T("Key |Taste ") + (n + 1) + "   (" + name + ")", false, () => StoreButton(n)));
            }
            put.IsEnabled = radio.On && radio.Station != null;
            menu.Items.Add(keys);
            menu.Items.Add(KeepStation());
            menu.Items.Add(put);
            menu.Items.Add(FindStation());
            Action<string, string, MenuItem> add = (place, name, to) => to.Items.Add(Item(name, radio.Place == place, () => {
                if (!radio.On) RadioOn(false);
                radio.Choose(place);
                radio.Save();
                if (!InLib()) ToggleLibrary();
            }));
            var lands = Note(Item("Stations by country|Sender nach Land", false, null), "Up to 500 for every country|Bis zu 500 pro Land", "länder country ausland türkei");
            foreach (var code in Radio.Places) add(code, Radio.PlaceName(code), lands);
            var kinds = Note(Item("Stations by genre|Sender nach Musikrichtung", false, null), "Rock, jazz, news ...|Rock, Jazz, Nachrichten ...", "genre stil art");
            foreach (var genre in Radio.Genres) add("tag:" + genre, genre == "classical" ? "Classical|Klassik" : genre == "news" ? "News|Nachrichten" : genre == "80s" ? genre : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(genre), kinds);
            menu.Items.Add(lands);
            menu.Items.Add(kinds);
            menu.Items.Add(Trip());
            menu.Items.Add(Note(TapeMenu(), "Wind back what you just missed|Zurückspulen, was du verpasst hast", "zurückspulen rewind live aufnahme verpasst"));
            var found = SongFound();
            var go = Note(Item(found == null ? T("To your song|Zu deinem Song") : T("To your song on|Zu deinem Song auf") + " " + AsHeader(found.Name), false, GoToSong), "When a station plays a kept song|Wenn ein Sender ihn gerade spielt", "gemerkt läuft alarm");
            go.IsEnabled = found != null;
            menu.Items.Add(go);
            var set = RadioSettings(); set.Header = T("Settings: radio|Einstellungen: Radio"); menu.Items.Add(set);
            return menu;
        }

        // ---------- 3: music ----------
        MenuItem MusicMenu()
        {
            var menu = Folder("Music|Musik",
                Note(Flip("Play my own music|Eigene Musik hören", music.On, () => { if (music.On) { MusicOff(); media.Send("wake"); } else if (music.Count == 0) OpenFolder(); else MusicOn(true); }), "Songs from your PC|Songs von deinem PC", "mp3 flac dateien lokal"),
                Words(), KeepSong(),
                Note(Item("Find this song online|Diesen Song im Netz suchen", false, FindSong), "Opens it in your music app|Öffnet ihn in deiner Musik-App", "f5 youtube spotify apple öffnen"),
                Loose(Note(LikedMenu(), "The songs you kept with the heart|Die Songs mit dem Herz", "herz favoriten likes lieblingssongs")),
                Note(Item("Queue (L)|Warteliste (L)", settings.View == View.List, ToggleList), "What comes next|Was als Nächstes kommt", "nächste liste playlist queue"),
                Note(Item("Recently played|Zuletzt gespielt", InLib(), ToggleLibrary), "Albums and playlists of your app|Alben und Playlists deiner App", "verlauf history gehört bibliothek library"),
                Note(Item("Search in the list|Song in der Liste suchen", searching, StartSearch), "Also F3, or click the top line|Auch mit F3 oder Klick oben", "suchen finden f3 search"),
                diary == null ? null : ReviewMenu(),
                Note(Flip("Shuffle|Zufällige Reihenfolge", Shuffling, SwitchShuffle), "For your music and your app|Für eigene Musik und Musik-App", "zufall mischen random"),
                RepeatMenu(),
                OwnMenu());
            var lists = Loose(Note(Item("Playlists", false, null), "The lists you saved in PEAK|Listen, die du in PEAK gespeichert hast", "wiedergabeliste"));
            string[] files = new string[0];
            try { if (Directory.Exists(music.Playlists)) files = Directory.GetFiles(music.Playlists, "*.m3u8"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            foreach (var f in files.OrderBy(f => f, Natural.Order).Take(40)) { string path = f; lists.Items.Add(Item(AsHeader(Path.GetFileNameWithoutExtension(f)), false, () => AddMusic(new[] { path }, true))); }
            lists.IsEnabled = files.Length > 0;
            menu.Items.Add(lists);
            var set = MusicSettings(); set.Header = T("Settings: music|Einstellungen: Musik"); menu.Items.Add(set);
            return menu;
        }

        MenuItem OwnMenu()
        {
            return Note(Folder(T("Manage my songs|Eigene Songs verwalten") + "  " + music.Count,
                Note(Item("Show the songs|Songs anzeigen", false, ShowSongs), "Your list on the display|Deine Liste auf dem Display"),
                Note(Item("Open a folder ...|Ordner öffnen ...", false, OpenFolder), "Replaces the list of songs|Ersetzt die Liste der Songs", "musikordner laden mp3 importieren"),
                Note(Item("Add files ...|Dateien hinzufügen ...", false, AddFiles), "The list stays, these come after it|Die Liste bleibt, diese kommen dazu", "songs mp3"),
                Note(Item("Save this list ...|Diese Liste speichern ...", false, SavePlaylist), "You find it under Playlists|Du findest sie unter Playlists", "playlist"),
                Note(Item("Empty the list|Liste leeren", false, () => { music.Clear(); selected = firstRow = 0; Say(T("LIST IS EMPTY|LISTE GELEERT")); }), "The files stay on the PC|Die Dateien bleiben auf dem PC", "löschen entfernen")),
                "Folders, files, lists|Ordner, Dateien, Listen", "ordner folder mp3");
        }

        // The keys beside play do the same: for the app when it plays, else for our own list.
        bool ForApp { get { return !Own && Source_ != null; } }
        bool Shuffling { get { return ForApp ? Source_.Shuffle : music.Shuffle; } }
        void SwitchShuffle() { if (ForApp) ToggleShuffle(); else ShuffleMusic(); menuAgain = clock.Elapsed.TotalSeconds + 0.7; }

        MenuItem RepeatMenu()
        {
            int mode = ForApp ? Source_.Repeat : music.Repeat;
            var menu = Item("Repeat|Wiederholen", false, null);
            string[] modes = { "Off|Aus", "All songs|Alle Songs", "This song|Diesen Song" };
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                menu.Items.Add(Pick(modes[i], mode == i, () => {
                    if (!ForApp) SetRepeat(n);
                    else if (Source_.CanRepeat) { media.Send("repeat:" + n); Say(T(RepeatNames[n])); menuAgain = clock.Elapsed.TotalSeconds + 0.7; }
                    else Say(T("PLAYER CANNOT DO THAT|KANN DER PLAYER NICHT"));
                }));
            }
            return Note(Row(menu), "For your music and your app|Für eigene Musik und Musik-App", "repeat loop schleife");
        }

        MenuItem ReviewMenu()
        {
            var menu = Note(Item("Look back|Rückblick", false, null), "What you heard, and how often|Was du gehört hast und wie oft", "verlauf history statistik charts wrapped");
            string[] names = { "What I heard|Was ich gehört habe", "My song charts|Meine Song-Charts", "My artists|Meine Künstler", "Stations heard most|Meistgehörte Sender", "My balance|Meine Bilanz" };
            string[] words = { "verlauf history zuletzt", "statistik top", "statistik interpreten top", "statistik radio top", "statistik stunden minuten" };
            for (int i = 0; i < names.Length; i++) { int n = i; menu.Items.Add(Note(Item(names[i], InReview() && reviewPage == i, () => { if (!InReview() || reviewPage != n) ToggleReview(n); }), null, words[i])); }
            menu.Items.Add(Note(Item("Your week|Deine Woche", false, ShowWeek), "The last seven days|Die letzten sieben Tage"));
            var span = Item("Period|Zeitraum", false, null);
            for (int i = 0; i < PeriodNames.Length; i++) { int n = i; span.Items.Add(Pick(PeriodNames[i], reviewPeriod == i, () => { reviewPeriod = n; reviewSeen = -1; })); }
            menu.Items.Add(Row(span));
            return menu;
        }

        // ---------- 4: sound ----------
        MenuItem SoundMenu()
        {
            var presets = Item("Sound character|Klangbild", false, null);
            for (int i = 0; i < Equalizer.Names.Length; i++) { int n = i; presets.Items.Add(Pick(Equalizer.Names[i], settings.EqPreset == i, () => PickPreset(n))); }
            var bass = Item("Bass", false, null);
            for (int i = 0; i < BassNames.Length; i++) { int n = i; bass.Items.Add(Pick(BassNames[n], settings.Bass == n, () => { settings.Bass = n; ApplyTone(); })); }
            var space = Item("Space|Raumklang", false, null);
            for (int i = 0; i < SpaceNames.Length; i++) { int n = i; space.Items.Add(Pick(SpaceNames[n], settings.Space == n, () => { settings.Space = n; ApplyTone(); })); }
            var blend = Item("Blend songs|Songs überblenden", false, null);
            foreach (int c in CrossTimes) { int n = c; blend.Items.Add(Pick(n == 0 ? "Off|Aus" : n + " s", settings.Cross == n, () => { settings.Cross = n; ApplyTone(); })); }
            return Folder("Sound|Klang",
                Note(Flip("Equalizer", settings.EqOn, SwitchEq), "Works for radio and your own music|Wirkt bei Radio und eigener Musik", "eq"),
                Note(presets, "Rock, pop, voice ... ready made|Rock, Pop, Sprache ... fertig", "voreinstellung preset eq rock pop"),
                Note(Item("Set the faders|Regler einstellen", false, () => { tonePage = false; if (!InEq()) ToggleEq(); }), "Ten faders, from low to high|Zehn Regler von tief bis hoch", "equalizer eq höhen tiefen mitten treble"),
                Note(Row(bass), "Deeper, also on small speakers|Tiefer, auch bei kleinen Boxen", "tiefen druck wumms lauter"),
                Note(Row(space), "Wider, or as in a room|Breiter oder wie im Raum", "3d surround stereo kopfhörer space"),
                Note(Flip("Same loudness for everything|Alles gleich laut", settings.Even, () => ChangeTone(0, 1, true)), "No song is louder than the others|Kein Song ist lauter als andere", "lautstärke normalisieren leiser volume replaygain"),
                Note(Row(blend), "One song flows into the next|Ein Song geht in den nächsten über", "crossfade übergang fade"),
                Note(Flip("Mute (M)|Ton stumm (M)", Silent, ToggleMute), "Or press the VOL knob|Oder den VOL-Knopf drücken", "stummschalten lautlos leise aus mute ton"),
                Note(Item("Show the sound page|Klang-Seite zeigen", false, ShowTone), "All of it at a glance|Alles auf einen Blick"));
        }

        bool Silent { get { return (Own && UsePlayer ? sound.Mute : mutedApp != null) || muted && !UsePlayer; } }

        // ---------- 5: the picture ----------
        MenuItem PictureMenu()
        {
            var scenes = Item("Animation", false, null);
            foreach (var scene in SceneOrder) { var s = scene; scenes.Items.Add(Item(SceneNames[(int)s], settings.Scene == s, () => PickScene(s))); }
            var names = StyleNames();
            var styles = Item("Style|Stil", false, null);
            if (StyleCount(settings.Scene) > 1) for (int i = 0; i < names.Length; i++) { int n = i; styles.Items.Add(Item(names[i], settings.Style % names.Length == i, () => SetStyle(n))); }
            styles.IsEnabled = styles.Items.Count > 0;
            var finish = Item("Housing|Gehäuse", false, null);
            foreach (var group in FinishGroups)
            {
                var folder = Item(group.Item1, false, null);
                foreach (var file in group.Item2.Split(' ')) { int n = Array.FindIndex(Finishes, f => f.File == file); folder.Items.Add(Try(Finishes[n].Name, settings.Finish == n, () => SetFinish(n, true), () => SetFinish(n, false))); }
                finish.Items.Add(Note(folder, group.Item3, "gehäuse housing skin design material"));
            }
            var colors = Item("Display color|Displayfarbe", false, null);
            for (int i = 0; i < Oel.Themes.Length; i++) { int n = i; colors.Items.Add(Try(Oel.Themes[i].Name, settings.Color == i, () => SetColor(n, true), () => SetColor(n, false))); }
            var set = PictureSettings(); set.Header = T("Settings: picture|Einstellungen: Bild");
            return Folder("Picture|Bild",
                Note(Item("Standard: song and spectrum|Standard: Song und Spektrum", settings.View == View.Info && !settings.Auto && settings.Scene == Scene.Spectrum, GoHome), "Back to the usual display|Zurück zur normalen Anzeige", "normal zurück home hauptanzeige"),
                Note(scenes, "Like the VIS key|Wie die Taste VIS", "visualizer effekt spektrum film szene"),
                Note(styles, "Another look of this animation|Anderes Aussehen der Animation", "variante style"),
                Note(Flip("Auto show|Auto-Show", settings.Auto, ToggleAuto), "Another animation with every song|Bei jedem Song eine andere", "automatisch wechseln animation"),
                Note(finish, "From chrome to jeans and lava|Von Chrom bis Jeans und Lava", "skin rahmen holz gold design aussehen farbe"),
                Note(Flip("Live housing|Live-Gehäuse", settings.Live, ToggleLive), "The galaxy turns, waves roll in|Galaxie dreht sich, Wellen rollen", "animiert bewegt animation galaxie opal neon glühwürmchen lava ozean abendrot gehäuse"),
                Note(colors, "The light of the dots|Farben für die Leuchtpunkte", "theme licht beleuchtung farben farbe"),
                Note(Dial("Own color: tone|Eigene Farbe: Ton", () => settings.Hue + "°", step => { settings.Hue = (settings.Hue + step * 5 + 360) % 360; SetColor(Oel.Own, false); }), "Any color you like|Jede Farbe, die du willst", "farbton displayfarbe"),
                Note(Dial("Own color: strength|Eigene Farbe: Kraft", () => settings.Rich + " %", step => { settings.Rich = Math.Max(0, Math.Min(100, settings.Rich + step * 10)); SetColor(Oel.Own, false); }), "From pale to strong|Von blass bis kräftig", "sättigung displayfarbe"),
                Note(Flip("Glow|Leuchteffekt", settings.Glow, ToggleGlow), "A soft light around the dots|Sanftes Licht um die Punkte", "helligkeit heller leuchten brightness"),
                ClipMenu(),
                Note(Item("Undo the look|Aussehen rückgängig", false, Undo), "One step back, also Ctrl+Z|Einen Schritt zurück, auch Strg+Z", "undo zurück"),
                set);
        }

        MenuItem ClipMenu()
        {
            clips.Scan();
            var originals = Loose(Note(Item(T("Original clips|Original-Clips") + "  " + clips.Files.Count, false, null), "Your own .lkd films|Eigene .lkd-Filme aus dem Ordner clips", "lkd pioneer filme delfin"));
            for (int g = 0; g < ClipLibrary.Groups.Length; g++)
            {
                var group = Item(ClipLibrary.Groups[g], false, null);
                for (int i = 0; i < clips.Files.Count; i++)
                {
                    int n = i;
                    if (ClipLibrary.Group(clips.Files[i]) == g) group.Items.Add(Item(ClipLibrary.Name(clips.Files[i]), settings.Scene == Scene.Clips && clips.Index == i, () => ShowClip(n)));
                }
                if (group.Items.Count > 0) originals.Items.Add(group);
            }
            originals.IsEnabled = clips.Files.Count > 0;
            return originals;
        }

        static readonly Tuple<string, string, string>[] FinishGroups = {
            Tuple.Create("Metal|Metall", "face dark gold copper damascus", "Chrome, gold, copper, steel|Chrom, Gold, Kupfer, Stahl"),
            Tuple.Create("Wood and cloth|Holz und Stoff", "walnut birch charred leather denim baize", "Warm and soft|Warm und weich"),
            Tuple.Create("Stone and ceramic|Stein und Keramik", "marble nero opal jade terrazzo porcelain pearl", "Cool and polished|Kühl und poliert"),
            Tuple.Create("Paint and plastic|Lack und Kunststoff", "piano red blue green chameleon carbon amber mint grape", "Shiny and colorful|Glänzend und farbig"),
            Tuple.Create("Nature and light|Natur und Licht", "galaxy neon fireflies lava ocean sunset", "For those who like it bold|Für alle, die es auffällig mögen"),
            Tuple.Create("90s car radio|90er-Autoradio", "din-black din-silver", "Another shape: flat, with smoked glass|Andere Form: flach, mit Rauchglas") };

        // ---------- 6: time and weather ----------
        MenuItem TimeMenu()
        {
            var days = Item("Alarm: days|Wecker: Tage", false, null);
            for (int i = 0; i < Alarm.Days.Length; i++) { int n = i; days.Items.Add(Pick(Alarm.Days[i], settings.AlarmDays == i, () => { settings.AlarmDays = n; AlarmChanged(); })); }
            var with = Loose(Note(Item("Alarm: wake me with|Wecker: wecken mit", false, null), "A station, your music or a tone|Sender, eigene Musik oder Weckton", "klingelton ton alarm"));
            var all = AlarmStations();
            for (int i = 0; i < all.Count; i++) { int n = i; with.Items.Add(Pick(AsHeader(all[i].Name), settings.AlarmWith == 0 && AlarmStation.Url == all[i].Url, () => WakeWith(n, all))); }
            with.Items.Add(Pick("My music|Eigene Musik", settings.AlarmWith == 1, () => WakeWith(all.Count, all)));
            with.Items.Add(Pick("Tone|Weckton", settings.AlarmWith == 2, () => WakeWith(all.Count + 1, all)));
            var loud = Item("Alarm: volume|Wecker: Lautstärke", false, null);
            foreach (int v in Loudness) { int n = v; loud.Items.Add(Pick(n + " %", settings.AlarmVolume == n, () => Keep(() => settings.AlarmVolume = n))); }
            var set = WeatherSettings(); set.Header = T("Settings: weather|Einstellungen: Wetter");
            return Folder("Time and weather|Zeit und Wetter",
                Note(Item("Show the clock|Uhr zeigen", settings.View == View.Clock, () => { settings.View = View.Clock; oel.Switch(); }), "Large, over the whole display|Groß über das ganze Display", "uhrzeit clock datum"),
                ShowWeather(), SetAlarm(),
                Note(Flip(T("Alarm on|Wecker an") + "  " + Alarm.Time(settings.AlarmTime), AlarmWaits, SwitchAlarm), "PEAK has to stay on for it|PEAK muss dafür an bleiben", "alarm einschalten"),
                Note(Row(days), "Once, every day or on workdays|Einmal, täglich oder werktags", "alarm"),
                with,
                Note(Row(loud), "It starts quietly and grows|Er beginnt leise und wird lauter", "alarm laut"),
                Note(Flip("Wake the PC for the alarm|PC zum Wecken aufwecken", settings.AlarmWake, () => { settings.AlarmWake = !settings.AlarmWake; PlanWake(); settings.Save(); }), "From standby, not when it is off|Aus dem Standby, nicht aus dem Aus", "standby ruhezustand energie alarm"),
                SleepMenu(),
                set);
        }

        // ---------- 7: what is set once ----------
        MenuItem SettingsMenu()
        {
            var language = Item("Language / Sprache", false, null);
            language.Items.Add(Pick("English", !settings.German, () => SetLanguage(false)));
            language.Items.Add(Pick("Deutsch", settings.German, () => SetLanguage(true)));
            return Folder("Settings|Einstellungen",
                Note(Row(language), "English or German|Deutsch oder Englisch", "language sprache englisch deutsch german"),
                WindowSettings(), StartSettings(), RadioSettings(), MusicSettings(), PictureSettings(), WeatherSettings(), KeySettings(), PhoneSettings(), AboutMenu());
        }

        MenuItem WindowSettings()
        {
            return Note(Folder("Window|Fenster",
                Note(Dial("Size|Größe", () => (int)Math.Round(Grown * 100) + " %", step => SetScale(Grown + step * 0.05, true)), "Or pull the lower right corner|Oder an der Ecke unten rechts ziehen", "größer kleiner zoom skalieren groß"),
                Note(Dial("Opacity|Deckkraft", () => settings.Opacity + " %", step => SetOpacity(Math.Max(30, Math.Min(100, settings.Opacity + step * 5)))), "How much shines through|Wie viel durchscheint", "durchsichtig transparent helligkeit"),
                Note(Flip("Always on top|Immer im Vordergrund", OnTop, ToggleTop), "PEAK stays above other windows|PEAK bleibt über anderen Fenstern", "overlay pin anheften oben vorne"),
                Note(Flip("Mini mode with keys|Mini-Modus mit Tasten", settings.MiniKeys, () => { if (settings.Mini) ToggleMiniKeys(); else Keep(() => settings.MiniKeys = !settings.MiniKeys); }), "Else only the bare display|Sonst nur das nackte Display", "schlank slim"),
                Note(Flip("Hide beside the clock|Neben der Uhr verstecken", settings.ToClock, () => Keep(() => settings.ToClock = !settings.ToClock)), "When you minimize PEAK|Wenn du PEAK minimierst", "minimieren tray infobereich taskleiste"),
                Note(Flip("Streamer view|Streamer-Ansicht", settings.Stream, ToggleStream), "Hides town and code for viewers|Verbirgt Ort und Code vor Zuschauern", "obs discord twitch privat stream verdeckt"),
                Note(Flip("Shortcut on the desktop|Verknüpfung auf dem Desktop", HasLink(DesktopFolder), () => FlipLink(DesktopFolder)), "To start PEAK quickly|Um PEAK schnell zu starten", "icon symbol link")),
                "Size, on top, streamer view|Größe, Vordergrund, Streamer", "window");
        }

        MenuItem StartSettings()
        {
            var intros = Item("Start animation|Start-Animation", false, null);
            intros.Items.Add(Pick("Random|Zufall", settings.Intro == 0, () => settings.Intro = 0));
            for (int i = 0; i < Oel.IntroNames.Length; i++) { int n = i + 1; intros.Items.Add(Item(Oel.IntroNames[i], settings.Intro == n, () => { settings.Intro = n; restart = n; })); }
            var outros = Item("Power-off animation|End-Animation", false, null);
            outros.Items.Add(Pick("Random|Zufall", settings.Outro == 0, () => settings.Outro = 0));
            for (int i = 0; i < Oel.OutroNames.Length; i++) { int n = i + 1; outros.Items.Add(Item(Oel.OutroNames[i], settings.Outro == n, () => { settings.Outro = n; preview = n; })); }
            return Note(Folder("Start and end|Start und Ende",
                Note(Flip("Start with Windows|Mit Windows starten", HasLink(StartupFolder), () => FlipLink(StartupFolder)), "PEAK is there when the PC is|PEAK ist da, wenn der PC an ist", "autostart hochfahren automatisch startup boot"),
                Note(intros, "A choice is shown at once|Die Auswahl wird gleich gezeigt", "intro anfang"),
                Note(outros, "A choice is shown at once|Die Auswahl wird gleich gezeigt", "outro ausschalten"),
                Note(Flip("Show the end when switching off|Ende beim Ausschalten zeigen", settings.Farewell, () => settings.Farewell = !settings.Farewell), "Off: PEAK closes at once|Aus: PEAK schließt sofort", "animation beenden schließen")),
                "Autostart and animations|Autostart und Animationen", "intro outro");
        }

        MenuItem RadioSettings()
        {
            return Note(Folder("Radio",
                Note(Flip("Preload stations|Sender vorladen", settings.Prewarm, () => Keep(() => settings.Prewarm = !settings.Prewarm)), "Switches at once, fewer ads|Schaltet sofort um, weniger Werbung", "vorwärmen schneller prewarm daten"),
                Note(Flip("Dodge ad breaks|Werbung ausweichen", settings.AdEscape, () => Keep(() => settings.AdEscape = !settings.AdEscape)), "Another station until it is over|Anderer Sender, bis sie vorbei ist", "werbepause werbepausen reklame ads überspringen vermeiden blocker"),
                Note(Flip("Report kept songs|Gemerkte Songs melden", settings.SongAlert, () => Keep(() => settings.SongAlert = !settings.SongAlert)), "When a station of yours plays one|Wenn dein Sender einen spielt", "alarm hinweis benachrichtigung"),
                Note(Flip("World trip: new cities first|Weltreise: neue Städte zuerst", settings.TripFill, () => Keep(() => settings.TripFill = !settings.TripFill)), "Fills your passport faster|Füllt deinen Pass schneller", "stempel pass"),
                Note(ZapMenu(), "What you see when you switch|Was du beim Umschalten siehst", "umschalten animation rauschen")),
                "Ads, preloading, station change|Werbung, Vorladen, Senderwechsel", "sender");
        }

        MenuItem MusicSettings()
        {
            var clear = Note(Item("Delete the history|Verlauf löschen", false, null), "Cannot be undone|Lässt sich nicht rückgängig machen", "daten privat");
            clear.Items.Add(Item("No, keep it|Nein, behalten", false, () => { }));
            clear.Items.Add(Item("Yes, delete everything|Ja, alles löschen", false, () => { diary.Clear(); Notice(T("HISTORY DELETED|VERLAUF GELÖSCHT")); }));
            var find = Item("Find songs in|Songs suchen in", false, null);
            for (int i = 0; i < FindNames.Length; i++) { int n = i; find.Items.Add(Pick(i == 0 ? "The app that plays|App, die spielt" : FindNames[i], settings.FindIn == i, () => Keep(() => settings.FindIn = n))); }
            return Note(Folder("Music and words|Musik und Liedtext",
                Note(Row(find), "Where F5 opens a song|Wo F5 einen Song öffnet", "f5 app spotify apple youtube"),
                Note(Flip("Words from the internet|Liedtexte aus dem Netz", settings.Lyrics, () => Keep(() => settings.Lyrics = !settings.Lyrics)), "Sends title and artist to lrclib.net|Schickt Titel, Künstler an lrclib.net", "lyrics songtext lrclib"),
                Note(Dial("Words earlier or later|Liedtext früher, später", () => (settings.LyricShift > 0 ? "+" : "") + (settings.LyricShift / 100.0).ToString("0.00", Lang.Culture) + " s", step => settings.LyricShift = Math.Max(-500, Math.Min(500, settings.LyricShift + step * 25))), "When the words do not fit|Wenn der Text nicht passt", "versatz lyrics synchron verzögerung"),
                diary == null ? null : Note(Flip("Keep a history|Verlauf führen", settings.Diary, () => { settings.Diary = !settings.Diary; reviewSeen = -1; settings.Save(); }), "It stays on this PC|Er bleibt auf diesem PC", "privat statistik history"),
                diary == null ? null : Note(Flip("Show your week by itself|Deine Woche von selbst zeigen", settings.Week, () => Keep(() => settings.Week = !settings.Week)), "Once a week, at the start|Einmal pro Woche beim Start", "rückblick wochenrückblick"),
                diary == null ? null : clear),
                "Search, words, history|Suche, Liedtext, Verlauf");
        }

        MenuItem PictureSettings()
        {
            var titles = Item("Show the song title|Songtitel einblenden", false, null);
            foreach (int i in Oel.TitleOrder) { int n = i; titles.Items.Add(Pick(Oel.TitleNames[i], settings.Titles == i, () => settings.Titles = n)); }
            var rest = Item("Films in pauses|Filme in Pausen", false, null);
            foreach (int m in new[] { 0, 1, 3, 10 }) { int n = m; rest.Items.Add(Pick(n == 0 ? "Off|Aus" : "After " + n + " min|Nach " + n + " Min", settings.Rest == n, () => Keep(() => settings.Rest = n))); }
            var speed = Item("Clips: speed|Clips: Tempo", false, null);
            foreach (int fps in new[] { 8, 12, 16, 20, 30 }) { int n = fps; speed.Items.Add(Pick(fps + (fps == 16 ? " (Original)" : " fps"), settings.ClipFps == fps, () => settings.ClipFps = n)); }
            var rate = Item("Frame rate|Bildrate", false, null);
            foreach (int f in new[] { 0, 60, 120, 180, -1 }) { int n = f; rate.Items.Add(Pick(n == 0 ? "Automatic|Automatisch" : n < 0 ? "Like the monitor|Wie der Monitor" : n + " fps", settings.Fps == n, () => settings.Fps = n)); }
            return Note(Folder("Picture|Bild",
                Note(Row(titles), "Over the animations|Über den Animationen", "titel name anzeigen"),
                Note(Row(rest), "When nothing plays|Wenn nichts spielt", "bildschirmschoner pause screensaver"),
                Note(Flip("React to all PC sound|Auf allen PC-Ton reagieren", settings.AllSound, () => settings.AllSound = !settings.AllSound), "Off: only to the music|Aus: nur auf die Musik", "spiele browser system animation"),
                Note(Row(rate), "Automatic saves power|Automatisch spart Strom", "fps ruckelt leistung flüssig hz akku"),
                Note(Flip("Show the frame rate|Bildrate anzeigen", showFps, () => showFps = !showFps), "Small, in the glass|Klein, oben im Glas", "fps"),
                Note(Row(speed), "Pictures per second|Bilder pro Sekunde", "geschwindigkeit lkd"),
                Note(Flip("Clips: smooth|Clips: weiche Übergänge", settings.Smooth, () => settings.Smooth = !settings.Smooth), "Blends the pictures|Überblendet die Bilder", "lkd"),
                Note(Flip("Clips: own colors|Clips: Originalfarben", settings.OwnColors, () => settings.OwnColors = !settings.OwnColors), "Off: in the display color|Aus: in der Displayfarbe", "lkd")),
                "Titles, pauses, frame rate|Titel, Pausen, Bildrate");
        }

        MenuItem WeatherSettings()
        {
            string now = town == null || settings.Stream ? "" : "  " + AsHeader(town.Name);
            var degrees = Item("Temperature|Temperatur", false, null);
            degrees.Items.Add(Pick("Celsius", !settings.Fahrenheit, () => settings.Fahrenheit = false));
            degrees.Items.Add(Pick("Fahrenheit", settings.Fahrenheit, () => settings.Fahrenheit = true));
            var forget = Note(Item("Forget the town|Ort vergessen", false, ForgetTown), "No more weather is fetched|Dann wird kein Wetter mehr geholt", "löschen privat");
            forget.IsEnabled = town != null;
            return Note(Folder("Weather|Wetter",
                Note(Item(T("Choose the town|Ort wählen") + now, false, ChangeTown), "Type the name of your town|Den Namen deines Orts eintippen", "stadt standort location city wetterort"),
                Note(Flip("Tell me before it rains|Vor Regen warnen", settings.RainAlert, () => settings.RainAlert = !settings.RainAlert), "A line on the display|Ein Hinweis auf dem Display", "hinweis schnee"),
                Note(Flip("Real weather in the pictures|Echtes Wetter im Bild", settings.RealSky, () => settings.RealSky = !settings.RealSky), "Rain and snow in landscapes|Regen und Schnee in Landschaften", "landschaft stadt schnee"),
                Row(degrees), forget),
                "Town, rain, temperature|Ort, Regen, Temperatur");
        }

        MenuItem KeySettings()
        {
            var clicks = Item("Key clicks|Klickgeräusche", false, null);
            string[] loud = { "Off|Aus", "Quiet|Leise", "Normal", "Loud|Laut" };
            for (int i = 0; i < 4; i++) { int n = i; clicks.Items.Add(Pick(loud[n], (settings.Click ? settings.ClickLevel : 0) == n, () => { Clicks.On = settings.Click = n > 0; if (n > 0) Clicks.Level = settings.ClickLevel = n; Clicks.Down(); })); }
            var keys = Note(Item("Which keys work everywhere|Welche Tasten überall gehen", false, null), "Ctrl+Alt+Shift and ...|Strg+Alt+Umschalt und ...", "global hotkey");
            string[] names = { "Space: play, pause|Leertaste: Start, Pause", "Left: previous|Links: zurück", "Right: next|Rechts: weiter", "M: remember the song|M: Song merken", "P: show or hide PEAK|P: PEAK zeigen oder verstecken" };
            for (int i = 0; i < names.Length; i++) { int n = i; keys.Items.Add(Item(names[i], false, () => Everywhere(n))); }
            return Note(Folder("Keys and knob|Tasten und Knopf",
                Note(Flip("Use every letter as a key|Alle Buchstaben als Tasten", settings.AllKeys, () => Oel.AllKeys = settings.AllKeys = !settings.AllKeys), "For those who know them all (F1)|Für Kenner, siehe Hilfe (F1)", "kurztasten shortcut tastatur"),
                Note(Flip("Keys that work everywhere|Tasten, die überall gehen", settings.HotKeys, () => { settings.HotKeys = !settings.HotKeys; if (settings.HotKeys) RegisterKeys(); else FreeKeys(); settings.Save(); }), "Also while you play a game|Auch während du spielst", "global hotkey spiel hintergrund"),
                keys,
                Note(Flip("Knob turns only the player|Knopf regelt nur den Player", settings.KnobPlayer, () => { settings.KnobPlayer = !settings.KnobPlayer; ShowKnob(); }), "Off: the volume of Windows|Aus: die Lautstärke von Windows", "lautstärke volume vol drehknopf"),
                Note(Row(clicks), "The sound of the radio keys|Der Ton der Radiotasten", "tastenton tastentöne ton geräusch klick")),
                "Letters, hotkeys, clicks|Buchstaben, Hotkeys, Klicks", "tastatur");
        }

        MenuItem PhoneSettings()
        {
            return Note(Folder("Phone|Handy", ConnectPhone(),
                Note(Flip("Allow phones|Handys erlauben", settings.Remote, () => SetRemote(!settings.Remote)), "Only in your own Wi-Fi|Nur in deinem eigenen WLAN", "fernbedienung wlan remote"),
                Note(Flip("Encrypted connection|Verschlüsselte Verbindung", settings.RemoteTls, () => { settings.RemoteTls = !settings.RemoteTls; if (settings.Remote) { SetRemote(true); if (!InPhone()) TogglePhone(); } else if (!demo) settings.Save(); }), "The phone warns once|Das Handy warnt einmal", "https sicher sicherheit"),
                Note(Item("New code|Neuer Code", false, () => { NewPhoneCode(); if (!InPhone()) TogglePhone(); }), "Locks out all phones|Trennt alle Handys", "sperren trennen passwort")),
                "Your phone as remote control|Dein Handy als Fernbedienung", "fernbedienung remote telefon");
        }

        MenuItem AboutMenu()
        {
            var menu = Folder("PEAK and updates|PEAK und Updates",
                installed != null ? Note(Item(T("Restart with |Neu starten mit ") + installed, false, () => { restartWanted = true; PowerOff(); }), "The new version is ready|Die neue Version ist bereit", "update")
                    : Note(Item("Check for updates|Nach Updates suchen", false, () => CheckForUpdate(true)), "You have PEAK |Du hast PEAK ", "aktualisieren neue version update"),
                Note(Flip("Update by itself|Updates automatisch", settings.Update, () => settings.Update = !settings.Update), "Looks once a day|Sieht einmal am Tag nach", "aktualisieren"),
                HelpEntry(),
                Note(Item("What would you like to hear?|Was möchtest du hören?", InWelcome(), ShowWelcome), "The first page once more|Die erste Seite noch einmal", "willkommen anfang start"),
                Note(Item("Report a problem|Problem melden", false, ReportProblem), "Opens a page on GitHub|Öffnet eine Seite auf GitHub", "fehler bug hilfe github kontakt"),
                Note(Item("Project page|Projektseite", false, () => { try { Launch("https://github.com/" + Updater.Repository); } catch (Exception) { } }), "Manual and source on GitHub|Anleitung und Quellcode auf GitHub", "github webseite homepage"));
            if (installed == null) AboutOf((MenuItem)menu.Items[0]).Text = T("You have PEAK |Du hast PEAK ") + updater.Current;
            var about = Note(Item("About PEAK|Über PEAK", false, null), "Version and license|Version und Lizenz", "version lizenz info impressum");
            foreach (var line in new[] { "PEAK " + updater.Current, T("Made by memduhtalha|Gemacht von memduhtalha"), T("Code: MIT   Design: CC BY-NC-ND|Code: MIT   Gestaltung: CC BY-NC-ND"), T("The name PEAK and its logo are reserved|Name PEAK und Logo vorbehalten") }) { var info = Item(line, false, null); info.Tag = "stay"; about.Items.Add(info); }
            menu.Items.Add(about);
            var reset = Note(Item("Reset all settings|Alles zurücksetzen", false, ResetAll), "Press twice. Kept songs stay|2 x drücken. Gemerktes bleibt", "reset werkseinstellung standard einstellungen");
            reset.Tag = "stay";
            menu.Items.Add(reset);
            return Note(menu, "Help, version, reset|Hilfe, Version, Zurücksetzen", "über version");
        }
    }
}
