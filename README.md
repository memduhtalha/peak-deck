# PeakDeck

**English** | [Deutsch](README.de.md)

![peak](docs/logos/peak-silver-1.png)

A retro car radio for your Windows desktop. It shows what Apple Music, Spotify or any other player
is playing on a glowing dot-matrix display, with live visualizers and a volume knob.

![Now playing](docs/screenshot-info.png)

![Smoked chrome housing](docs/screenshot-dark.png)

![Menu on the display](docs/menu.gif)

![The weather](docs/weather.png)

![The world trip](docs/worldtrip.png)

![The sound page](docs/sound.png)

![The phone as a remote control](docs/phone.png)

![Words to sing along](docs/lyrics.gif)

![History and charts](docs/charts.png)

![Eight housings](docs/housings.png)

![Eight more housings](docs/housings-2.png)

![PEAK films](docs/films.gif)

![Landscapes](docs/landscapes.gif)

![Equalizer](docs/screenshot-eq.png)

![Alarm clock](docs/screenshot-alarm.png)

## Features

- Title, artist, cover and progress of whatever Windows says is playing
- Queue, search and recently played for Apple Music and Spotify
- Volume knob for the player's own volume
- Visualizers that hear only the player: ten spectrum styles, VU meters, oscilloscope, films
- The song name is built anew every now and then in one of thirteen ways: snow, split flaps, a laser, an eagle or a climber brings it ...
- Screens change with a show: an avalanche, the wings of the eagle, a strip of film, a skier who cuts the picture in two ...
- Mini mode (`K`): only the display in a slim frame, for a corner of the screen. It stays on top, catches at the edges, and its keys appear with the mouse
- Landscapes made of music (`J`): Alps, volcano, desert, stormy sea, northern lights, palm beach, waterfalls, moon base, Mount Fuji, thunderstorm, dragon castle, or a round trip through all of them
- Cities at night: Istanbul, New York, Tokyo, Paris, London, Berlin, or a world tour through all of them
- PEAK films: four short stories around the summit (a climb with a flag at the top, a ski run ahead of an avalanche, an eagle, a night drive over the pass); they also start by themselves after three minutes without music (menu: *Films in pauses*)
- Sparing: a fast screen gets every second picture, and nothing is painted while another window covers PEAK, the PC is locked or the monitor is off
- A world trip (`F6`): the globe turns, `Enter` stops it somewhere and you hear a radio station from there, with the local time and weather. `Left`/`Right` fly on to the next city, `Up`/`Down` choose another station, `Esc` goes back to what you heard before. 66 cities, real day and night
- The weather on the display (`F4`): now, the next 24 hours and the week, drawn and moving. It tells you up to an hour before it rains, the clock shows the temperature, and when it rains or snows outside it does so in the landscapes and cities too. Weather data by [Open-Meteo.com](https://open-meteo.com/) (CC BY 4.0), free for non-commercial use, no account; only the town you type in is sent there
- Better sound for radio and your own music (`E` twice): every song and station equally loud (measured like the streaming services do, -14 LUFS, remembered for the next time), songs that blend into each other (2 to 12 seconds), a bass that small speakers can play too, and space: wide, room or headphones. A limiter keeps it from distorting. Spotify and Apple Music play by themselves and are not changed
- Your phone as a remote control (`F2`): scan the code on the display, no app and no account. It shows the display live and has play, skip, volume, winding, station search, your songs, lyrics and the sleep timer. It works only in the same Wi-Fi and only with the secret code; Windows asks once whether PEAK may be reached (choose private networks). The connection is not encrypted, so use it at home, not in a public Wi-Fi. Off until you press `F2`; `Del` on that page switches it off, the menu makes a new code that locks out all phones
- Words to sing along (`Y`), line by line in time with the song, from a `.lrc` file beside your music or from the free [LRCLIB](https://lrclib.net). Off until you agree: title and artist are sent there, and only while the words are open. `Up`/`Down` and `Enter` jump to a line; on the radio `Enter` says which line is sung now; `,` and `.` shift the words
- Look back (`U`): what you heard, your own charts of songs, artists and stations with arrows like in the hit parade, and how many hours it was. `Enter` plays it again; a song that was just on the radio comes back from the time machine. All of it stays in `history.txt` on your PC and can be switched off or deleted in the menu
- A real menu on the display with seven categories (radio, music, sound, display, design, time, system); housings and colors are shown live while you browse
- Sixteen housings (menu: *Design*): silver, smoked chrome, carbon, walnut, brushed gold, piano black, mother of pearl, red metallic, midnight blue, racing green, chameleon paint, copper, white and black marble, leather, Damascus steel; smoked chrome, carbon and Damascus steel light their keys in the display color
- Plays your own music: folders, files, playlists, drag and drop
- Internet radio with search and favorites; a lost connection is joined again without a gap
- Soft change of stations: the old one plays on until the new one is heard, then they cross
- Time machine for the radio: pause the live program, rewind up to 30 minutes, return to live with one key
- Turkish song titles with their proper letters, even when the station sends them without
- Shuffle and repeat keys for your own music, and for players that allow it
- Song recognition for stations that do not tell what they play (needs your own AudD key)
- Ten band equalizer with presets for your own music and the radio
- Sleep timer, and an alarm clock that wakes you with a station, your own music or a tone
- Everything moves with the beat: palms, street lamps, lighthouse, fish and stars
- The song title comes back over the visualizers every now and then, each time with another movement
- 28 color themes, five of them in motion (northern lights, rainbow, dance floor, slow color change, lava), plus your own mixed color, nine start and nine end animations about the summit and the eagle, smooth up to 180+ fps
- Updates itself from GitHub releases

## Screenshots

| VU meters | Oscilloscope |
|---|---|
| ![VU meters](docs/screens/vu.png) | ![Oscilloscope](docs/screens/scope.png) |

| Peak | Ring |
|---|---|
| ![Peak](docs/screens/peak.png) | ![Ring](docs/screens/ring.png) |

| Istanbul | New York |
|---|---|
| ![Istanbul](docs/screens/istanbul.png) | ![New York](docs/screens/newyork.png) |

| Tokyo | Paris |
|---|---|
| ![Tokyo](docs/screens/tokyo.png) | ![Paris](docs/screens/paris.png) |

| London | Berlin |
|---|---|
| ![London](docs/screens/london.png) | ![Berlin](docs/screens/berlin.png) |

| Highway | Skyline drive |
|---|---|
| ![Highway](docs/screens/highway.png) | ![Skyline drive](docs/screens/skyline.png) |

| Tunnel | Dolphins |
|---|---|
| ![Tunnel](docs/screens/tunnel.png) | ![Dolphins](docs/screens/dolphins.png) |

| Whales | Jellyfish |
|---|---|
| ![Whales](docs/screens/whales.png) | ![Jellyfish](docs/screens/jellyfish.png) |

| School of fish | Hyperspace |
|---|---|
| ![School of fish](docs/screens/fish.png) | ![Hyperspace](docs/screens/hyperspace.png) |

| Neon grid | Vinyl |
|---|---|
| ![Neon grid](docs/screens/neongrid.png) | ![Vinyl](docs/screens/vinyl.png) |

| Cassette | CD |
|---|---|
| ![Cassette](docs/screens/cassette.png) | ![CD](docs/screens/cd.png) |

| Cover | Clock |
|---|---|
| ![Cover](docs/screens/cover.png) | ![Clock](docs/screens/clock.png) |

| Spectrum | Queue |
|---|---|
| ![Spectrum](docs/screens/spectrum.png) | ![Queue](docs/screenshot-queue.png) |

| Alps | Switching on: ignition |
|---|---|
| ![Alps](docs/screens/alps.png) | ![Ignition](docs/screens/ignition.png) |

| Switching on: summit | Switching off: sunset at the hut |
|---|---|
| ![Summit](docs/screens/start.png) | ![Sunset at the hut](docs/screens/sunset.png) |

## Install

You need Windows 10 (2004 or newer) or Windows 11. Nothing else: the program is built by the C#
compiler that comes with Windows.

1. Download the source code (ZIP) from the [latest release](https://github.com/memduhtalha/peak-deck/releases/latest) and unpack it.
2. Double-click `Start.bat`. The first start builds `PeakDeck.exe`.

## Use

There is no need to learn any keys. `Tab` (or `MENU`) opens the menu, and the star on the left, *Quick access*, leads to the words of the song, the station search, the world trip, weather, sound, alarm clock, history and phone. `DISP` switches between info, film, words and clock.

Of the letters only `L` (list), `Y` (words), `D` (display), `F` (keep the station), `K` (mini mode) and `M` (mute) do something, so that a wrong key changes nothing. To use all the letters and digits of this table, switch on System ▸ Behavior ▸ *Use every letter as a key*.

| Key | Action |
|---|---|
| `1`-`9` | Visualizer (press again: full screen); `9` are the cities, `0` the PEAK films |
| `J` | Landscapes; `V` goes to the next one |
| `V` | Next style |
| `Space`, `←`, `→` | Play / pause, previous, next |
| Hold `←`, `→` or the skip buttons | Rewind, fast forward (gets faster) |
| `↑`, `↓`, mouse wheel | Volume |
| `M`, `S` | Mute the music, switch player, own music or radio |
| `L`, `P` | Queue, search and recently played |
| `O` | Own music: open a folder |
| `X`, `R` | Shuffle, repeat (also the two small keys beside the transport keys) |
| `E` | Equalizer; twice: the sound page |
| `F4` | The weather |
| `F6` | World trip |
| `F5` | Find the song that plays now in Apple Music, also from the radio |
| `Z`, `W` | Sleep timer, set the alarm |
| `A` | Automatic show: changes the visualizer by itself and always shows the song |
| `H` | Which song is on the radio? |
| `Q`, `Backspace` | Radio: this song from the beginning, back to live |
| `Shift` + `←`, `→` | 10 seconds back or forward |
| `Tab` | Menu on the display |
| `Ctrl+Z` | Undo the last change of the look |
| `F1` | Help on the display: all keys |
| `F2` | Connect a phone (`Enter` = done, `Del` = off) |
| `Y` | Words of the song (`Up`/`Down`, `Enter` = jump, `,` `.` = later, earlier) |
| `U` | Look back: history, charts, balance (arrows = page, `Tab` = period) |
| `D`, `C` | Display mode, color |
| `I` | Song title over the visualizers: every 20 (standard), 45 or 90 seconds, for new songs only, always, never |
| `Home` | Standard screen: the song with its spectrum (PeakDeck starts with it) |
| `+`, `-`, drag the lower right corner | Window size |
| `K` or double-click | Mini mode on and off (size there: `+`, `-` or `Ctrl` + mouse wheel) |
| `T` or the pin button | Overlay: stay on top of other windows |
| `Esc` twice | Power off (once more: skip the end animation) |

On the radio itself: turn the knob for volume and press it to mute. `VIS` shows the next visualizer,
hold it for another style of the same one (for example whales instead of dolphins). `EQ` opens the
equalizer, hold it for the next preset.

Press `MENU` or `Tab` for the menu on the display. Use the mouse wheel, the arrow keys or simply the mouse;
`Enter` or click to choose, right-click, the key *Back* below the display, `MENU` or `Esc` to go back. The wheel scrolls what is on the display; over the knob and the housing it is always the volume. A right-click on the housing opens the same entries as a quick menu. The interface
follows the language of Windows (German or English); change it under System, *Language / Sprache*. If something goes wrong, PEAK writes it to `crash.txt` next to the program; the file stays on your PC.

## Your own music

Drag songs, folders or playlists onto the radio, or press `O` and choose a folder.

- Plays MP3, M4A, FLAC, WAV, WMA, OGG and Opus, with titles and covers from the files.
- `LIST` shows the songs, `SEARCH` finds one, `Del` takes it out of the list (the file stays).
- The small keys left and right of the transport keys (or `X` and `R`) are shuffle and repeat.
  They glow while they are on; repeat goes from all songs to this song to off.
- Dropped songs join the list while your music plays. *My music > Playlists* saves the list (`.m3u8`).
- PeakDeck remembers the list, the song and the position.

## Equalizer

`EQ` or `E` shows ten faders from 32 Hz to 16 kHz. Drag them with the mouse, use the mouse wheel or the
arrow keys. The arrows beside the name (or `Tab`) switch the preset, `Enter` turns the equalizer on and off.

It works for your own music and the internet radio. Apple Music and Spotify play in their own
programs, where PeakDeck cannot change the sound.

## Sleep timer and alarm clock

**Sleep timer:** `Z` steps through 15, 30, 45, 60, 90 and 120 minutes and off again. The clock view shows the time left.
In the last 30 seconds the music fades, then it pauses and PeakDeck switches off. With the alarm on,
the dimmed clock stays instead. `Z` during the fade gives you 15 more minutes.

**Alarm clock:** press `W` or hold `DISP`. Type the time (`0` `7` `3` `0`) or set it with the mouse wheel, clicks or the
arrow keys. `Enter` switches the alarm on and off. Days, sound and volume are also in the menu under *Alarm clock*.

- When it rings: `Space` = off; `Z`, a click on the display or a press on the knob = snooze for 10 minutes.
- The music gets louder over 30 seconds. If the station does not answer, the tone starts after about 12 seconds.
- If Windows is muted or below 25 %, the alarm sets it to at least 25 %.
- **PeakDeck must be running, and the PC on or in standby.** It can wake the PC from standby only if Windows allows it in
  the power options (*Allow wake timers*). It cannot start a PC that is shut down.

## Internet radio

Press `SRC` until the display says RADIO, or pick *Radio* in the menu. Your music pauses meanwhile.

- `LIST` shows the stations, favorites first. `SEARCH` finds stations by name, genre or country:
  `kral`, `jazz`, `turkey rock`.
- `F` keeps a station (or hold `LIST`), `Ctrl`+`1`-`9` tunes to a favorite, the skip buttons step through the list you chose the station from.
- The menu lists stations by country and genre.

PeakDeck fetches the stations itself and keeps a few seconds of program in reserve, up to half a
minute where the station allows it. If the connection breaks, it connects again at once and goes on
exactly where the sound stopped. If that takes longer than the reserve lasts, PeakDeck reconnects by itself and keeps trying until the station is back.

**Changing the station.** The old station plays until the first sound of the new one arrives, then they cross. A tuner
scale runs on the display meanwhile. If the new station does not answer for ten seconds, PeakDeck stays with the old one.

**Time machine.** PeakDeck keeps the last 30 minutes of the station in memory, from the moment you switch it on.

- `Space` pauses the program; later it goes on exactly there.
- Hold `←` or the back button to rewind, `→` to wind forward. A cassette runs on the display and shows how far back you
  are and what time it was then. A click on the bar at the bottom jumps straight to a place.
- `Q` plays the song from its beginning, if the station sends its titles and you were there when it began.
- `Backspace` or a click on *LIVE* takes you back to the program on air.

During a pause PeakDeck goes on loading until the memory is full. Everything is dropped when you change the station or
switch off; nothing is written to the disk. Winding does not work for the few stations that only Windows itself can play.

**Which song is this?** PeakDeck shows the title when the station sends it. For KRAL FM and KRAL POP it
asks the station's website. For all others there is song recognition, which is off until you set it up:
press `H`, get an access key (API token) from [AudD](https://audd.io/) and paste it. Then PeakDeck
recognizes songs by itself, about one request per song, or whenever you press `H`. The first 300
requests are free, after that AudD charges for them. Each request sends 11 seconds of the radio
program to AudD, never your microphone. The key is stored encrypted on your PC.

Many Turkish stations send their titles without Turkish letters. PeakDeck then looks up the right
spelling (and the cover) in Apple's public music search; only artist and title are sent.

The stations come from the free directory [radio-browser.info](https://www.radio-browser.info). The coasts of the globe come from [Natural Earth](https://www.naturalearthdata.com) (public domain). PeakDeck
sends it your search text and the chosen station, and connects directly to the station you listen to.

## Updates

At every start PeakDeck asks GitHub for the latest release. If it is newer, it is downloaded, built
and installed in the background; your settings and clips stay. If anything fails, the old version
stays as it was. The new version runs from the next start (or use *Restart with ...* in the menu).

Turn this off with *Install updates automatically* in the menu, or check by hand with *Check
for updates*. In a `git clone` PeakDeck only tells you about a new version; use `git pull`.

An update runs the code published in this repository on your computer, so only install PeakDeck from
a source you trust.

## Original animations (optional)

PeakDeck can play the `.lkd` animations of [carozerra](https://github.com/youxufkhan/carozerra).
They are original car stereo animations, **not part of this project**, for private use only:

```
powershell -ExecutionPolicy Bypass -File Get-Clips.ps1
```

## Development

Plain C# 5 in `src/`, built by `Start.bat build`. `tools/faceplate.py` renders the faceplate,
`tools/skins.py` the other materials (Python with numpy, scipy, pillow). `PeakDeck.exe --snapshot <folder>` renders test pictures.

To publish a new version: raise the number in `VERSION`, set `Repository` in `src/Updater.cs` if
you forked, push, and create a GitHub release with the tag `v` + that number (for example `v1.1.0`).

## Notes

Apple Music and Spotify have no public API for their queue or volume on Windows, so PeakDeck
operates their windows through UI Automation. A new app version can break that.

Independent fan project, not affiliated with any car audio or music company.
[MIT license](LICENSE).
