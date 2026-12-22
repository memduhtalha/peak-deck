# PEAK manual

[Back to the start page](../README.md) · [Deutsch](MANUAL.de.md)

## Controls

> This manual describes the coming version 1.5. For 1.4.1 see [its own manual](https://github.com/memduhtalha/peak-deck/blob/v1.4.1/docs/MANUAL.md).

You need only five keys, and they do the same everywhere:

- `Tab` opens and closes the menu, whatever is on the display.
- `Esc` goes one step back. Only on the main display it switches PEAK off.
- `Enter` takes what is marked.
- The arrow keys move the mark. Where there is nothing to choose, they are volume and track.
- `Space` is play and pause.

**Looking for something? Press Tab and just type.** "autostart" finds *Start with Windows*, "color display" finds *Display color*. The order of the words and small typing errors do not matter, and the lowest line says where the setting lives.

**The menu** has seven groups: *Now* (what you need most), *Radio*, *Music*, *Sound*, *Picture*, *Time and weather* and *Settings*. Everything you set once and then forget is under *Settings*. The lowest line of the display tells what the marked line does. Lines with two arrows are changed right there with `←` and `→`.

Of the letters only `L` (list), `Y` (words), `D` (display), `F` (keep the station), `K` (mini mode) and `M` (mute) do something, so that a wrong key changes nothing. To use all the letters and digits of this table, switch on *Settings* ▸ *Keys and knob* ▸ *Use every letter as a key*.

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
| `X`, `R` | Shuffle, repeat (also the two small keys on the radio) |
| `E` | Equalizer; twice: the sound page |
| `F4` | The weather |
| `F6` | World trip |
| `F7` | Go to the station that plays one of your remembered songs right now |
| `F5` | Find the song that plays now, also from the radio. The first time PEAK asks where; later you change it under Settings ▸ Music and words ▸ Find songs in: the app that plays, Apple Music, Spotify, YouTube or YouTube Music |
| `Z`, `W` | Sleep timer, set the alarm |
| `A` | Automatic show: changes the visualizer by itself and always shows the song |
| `Q`, `Backspace` | Radio: this song from the beginning, back to live (both only with *Use every letter as a key*, else in the menu under Radio ▸ Time machine) |
| `Shift` + `←`, `→` | 10 seconds back or forward |
| `Tab` | Menu on the display, everywhere |
| `F3` | Search in the list (songs or stations) |
| `Ctrl+Z` | Undo the last change of the look |
| `F1` | Help on the display: all keys |
| `F2` | Connect a phone (`Enter` = done, `Del` = off) |
| `Y` | Words of the song (`Up`/`Down`, `Enter` = jump, `,` `.` = later, earlier) |
| `U` | Look back: history, charts, balance (arrows = page, click on the period or menu = another period) |
| `D`, `C` | Display mode, color |
| `I` | Song title over the visualizers: every 20 (standard), 45 or 90 seconds, for new songs only, always, never |
| `Home` | Standard screen: the song with its spectrum (PEAK starts with it) |
| `+`, `-`, drag the lower right corner | Window size |
| `K` or double-click | Mini mode on and off; in the mini mode a double-click switches between *with keys* and *slim* (size there: `+`, `-` or `Ctrl` + mouse wheel) |
| `T` | Stay on top of other windows (Settings ▸ Window) |
| `Esc` | One step back; on the main display power off: the closing animation plays, then PEAK closes by itself; press again to cut it short (can be switched off in the menu) |

On the radio itself: turn the knob for volume and press it to mute. Below the display are `SRC` (source), `MENU`, shuffle, back, play, next, repeat, the heart (remember the song), `VIS` (next animation), `DISP` (info, film, words, clock) and `LIST`. Holding a key only ever means winding, with back and next.

In the menu use the mouse wheel, the arrow keys or the mouse;
`Enter` or click to choose, right-click, `MENU` or `Esc` to go back. The wheel scrolls what is on the display; over the knob and the housing it is always the volume. In lists `←`, `→` and `Page up/down` go one page, `Home` and `End` to the ends; `F3` or a click on the head line searches. A right-click on the housing opens the menu as a Windows menu. The interface
follows the language of Windows (German or English); change it under *Settings* ▸ *Language / Sprache*. If something goes wrong, PEAK writes it to `crash.txt` next to the program; the file stays on your PC.

## Your own music

Drag songs, folders or playlists onto the radio, or press `O` and choose a folder.

- Plays MP3, M4A, FLAC, WAV, WMA, OGG and Opus, with titles and covers from the files.
- `LIST` shows the songs, `F3` finds one, `Del` takes it out of the list (the file stays).
- The two small keys with the arrows (or `X` and `R`) are shuffle and repeat.
  They glow while they are on; repeat goes from all songs to this song to off.
- Dropped songs join the list while your music plays. *Music* ▸ *Manage my songs* saves the list (`.m3u8`); it is then under *Music* ▸ *Playlists*.
- PEAK remembers the list, the song and the position.

## Internet radio

Press `SRC` until the display says RADIO, or pick *Radio* in the menu. Your music pauses meanwhile.

- `LIST` shows the stations, favorites first. `F3` finds stations by name, genre or country:
  `kral`, `jazz`, `turkey rock`. A country lists up to 500 stations; where a station tells its song, the list shows it beside the name.
- PEAK fetches the stations you will probably hear next silently ahead: the next and the one before in your row, the one marked in the list, and on the world trip the station of the next city while the plane flies. Switching is then at once, a song that has just begun is heard from its start, and the ad some stations play to everyone who tunes in is over before you are there. The world trip prefers stations without such ads. Can be switched off under *Settings* ▸ *Radio*.
- The station you leave stays fetched for 20 seconds, so switching back is at once. If a station breaks off, PEAK quietly takes another address of the same station from the directory.
- Ad breaks the station marks in its data: PEAK switches to a near station meanwhile and comes back when the ad is over. Your stations are watched for your remembered songs (♥): when one plays, the display tells you and `F7` takes you there. Both can be switched off under *Settings* ▸ *Radio*.
- A station that sends one side louder than the other (KRAL FM does, by 8 dB) is evened out by itself after a few seconds.
- `F` keeps a station, the skip buttons step through the list you chose the station from. Your favorites are listed with the ones you hear most on top.
- **Six station memories** as on a car radio: `Ctrl`+`1`-`6` tunes, `Ctrl`+`Shift`+`1`-`6` stores the station that plays. Also under *Radio* ▸ *Station keys 1-6* and *Put this station on a key*.
- **Remember a song:** the heart key, or *Now* ▸ *Remember this song*. The list is under *Music* ▸ *Remembered songs*; from there you open a song in Apple Music, Spotify or YouTube. It stays in `liked.txt` on your PC.
- **If a station does not answer**, PEAK looks for the same station under another address. If it plays there, favorites and station keys keep the new address.
- The PEAK sign **beside the clock**: a click shows or hides the radio, a right click gives pause, next, remember the song and your stations. With *Settings* ▸ *Window* ▸ *Hide beside the clock*, minimizing hides PEAK there.
- **Keys that work everywhere** (also while another program is in front): `Ctrl`+`Alt`+`Shift` and `Space` (pause), `Left`/`Right` (previous/next), `M` (remember the song), `P` (show or hide PEAK). Can be switched off under *Settings* ▸ *Keys and knob*.
- **Your week:** once a week PEAK shows the last seven days for a moment, if you listened for half an hour or more. Any time under *Music* ▸ *Look back*.
- **Report a problem** under *Settings* ▸ *PEAK and updates* opens a new GitHub issue (GitHub account needed). Only the PEAK and Windows version are filled in; nothing is sent until you press the button there.
- The menu lists stations by country and genre.

PEAK fetches the stations itself and keeps a few seconds of program in reserve, up to half a
minute where the station allows it. If the connection breaks, it connects again at once and goes on
exactly where the sound stopped. If that takes longer than the reserve lasts, PEAK reconnects by itself and keeps trying until the station is back.

**Changing the station.** The old station plays until the first sound of the new one arrives, then they cross. Meanwhile the
display tells one of six short stories from the mountains: two climbers in a snowstorm, the flight of the eagle, lamps
answering from summit to summit, a ride in the cable car, the drive through a mountain tunnel, or the frequency band
whose strongest station is a real peak. Each ride goes on for as long as the station needs, and at its end the new name
stands there in the lettering of the logo. They take turns, or you pick one under *Settings* ▸ *Radio* ▸ *Station change*. If the new station does not answer for ten seconds, PEAK stays with the old one.

**Time machine.** PEAK keeps the last 30 minutes of the station in memory, from the moment you switch it on.

- `Space` pauses the program; later it goes on exactly there.
- Hold `←` or the back button to rewind, `→` to wind forward. A cassette runs on the display and shows how far back you
  are and what time it was then. A click on the bar at the bottom jumps straight to a place.
- `Q` plays the song from its beginning, if the station sends its titles and you were there when it began.
- A click on *LIVE* (or *Radio* ▸ *Time machine* ▸ *Back to live*) takes you back to the program on air.

During a pause PEAK goes on loading until the memory is full. Everything is dropped when you change the station or
switch off; nothing is written to the disk. Winding does not work for the few stations that only Windows itself can play.

**Which song is this?** PEAK shows the title when the station sends it. For KRAL FM and KRAL POP it
asks the station's website. Some stations
do not tell their songs at all; there it shows the name of the station.

Many Turkish stations send their titles without Turkish letters. PEAK then looks up the right
spelling (and the cover) in Apple's public music search; only artist and title are sent.

The stations come from the free directory [radio-browser.info](https://www.radio-browser.info). The coasts of the globe come from [Natural Earth](https://www.naturalearthdata.com) (public domain). PEAK
sends it your search text and the chosen station, and connects directly to the station you listen to.

## PEAK in a stream (Discord, OBS)

Share the PEAK window with sound: radio and your own music are heard in the stream. Spotify and Apple Music play in their own programs; share the whole screen with sound for them.

*Settings* ▸ *Window* ▸ *Streamer view* keeps the picture moving behind a game and hides your town, the times of the sun, the phone code and personal notes on the display. The country of the stations, your history and kept songs still show when you open them yourself.

## No internet, no speaker

Without internet the radio shows a transmitter mast and goes on by itself when the connection is back; `Enter` or a click on the display starts your own music. When there is no speaker (the headset is off, for example), PEAK waits and then goes on.

## Equalizer

*Sound* ▸ *Set the faders* (or `E`) shows ten faders from 32 Hz to 16 kHz. Drag them with the mouse, use the mouse wheel or the
arrow keys. The arrows beside the name (or `Page up/down`) switch the preset, `Enter` turns the equalizer on and off.

It works for your own music and the internet radio. Apple Music and Spotify play in their own
programs, where PEAK cannot change the sound.

## Sleep timer and alarm clock

**Sleep timer:** *Now* ▸ *Sleep timer* (or `Z`) steps through 15, 30, 45, 60, 90 and 120 minutes and off again. The clock view shows the time left.
In the last 30 seconds the music fades, then it pauses and PEAK switches off. With the alarm on,
the dimmed clock stays instead. `Z` during the fade gives you 15 more minutes.

**Alarm clock:** *Now* ▸ *Set the alarm* (or `W`). Type the time (`0` `7` `3` `0`) or set it with the mouse wheel, clicks or the
arrow keys. `Enter` switches the alarm on and off. Days, sound and volume are also in the menu under *Time and weather*.

- When it rings: `Space` = off; `Z`, a click on the display or a press on the knob = snooze for 10 minutes.
- The music gets louder over 30 seconds. If the station does not answer, the tone starts after about 12 seconds.
- If Windows is muted or below 25 %, the alarm sets it to at least 25 %.
- **PEAK must be running, and the PC on or in standby.** It can wake the PC from standby only if Windows allows it in
  the power options (*Allow wake timers*). It cannot start a PC that is shut down.

## Everything PEAK can do

- Title, artist, cover and progress of whatever Windows says is playing
- Queue, search and recently played for Apple Music and Spotify
- Volume knob for the player's own volume
- Visualizers that hear only the player: ten spectrum styles, VU meters, oscilloscope, films
- The song name is built anew every now and then in one of thirteen ways: snow, split flaps, a laser, an eagle or a climber brings it ...
- Screens change with a show: an avalanche, the wings of the eagle, a strip of film, a skier who cuts the picture in two ...
- Mini mode (`K`): the display in a small frame for a corner of the screen, in two forms. *With keys* has a row below the display: source, back, play, next, mute, heart (remember the song), slim, back to the large radio and off; small lights show mute and a remembered song. *Slim* is only the display, its keys come with the mouse. It stays on top, catches at the edges and the mouse wheel is the volume
- Landscapes made of music (`J`): Alps, volcano, desert, stormy sea, northern lights, palm beach, waterfalls, moon base, Mount Fuji, thunderstorm, dragon castle, or a round trip through all of them
- Cities at night: Istanbul, New York, Tokyo, Paris, London, Berlin, or a world tour through all of them
- PEAK films: four short stories around the summit (a climb with a flag at the top, a ski run ahead of an avalanche, an eagle, a night drive over the pass); they also start by themselves after three minutes without music (*Settings* ▸ *Picture* ▸ *Films in pauses*)
- Sparing: a fast screen gets every second picture, and nothing is painted while another window covers PEAK, the PC is locked or the monitor is off
- A world trip (`F6`): the globe turns; `Enter` or a click lets it roll out, and it stops exactly at the country its name shows, every city ticking past. Pull the globe with the mouse and let go to give it a push. You hear a music station from there (news, talk and religion are left out, and it remembers which ones you heard), with the local time and weather. `Up`/`Down` choose another station, `Left`/`Right` fly to the next city, `Esc` goes back to your music; the keys are shown on the display. Every new city gets a stamp in your passport (66 cities), real day and night. A plane flies from city to city with its contrail and shadow, golden lines show the way of the trip, and a new song or station slides in while waves go out from the city
- The weather on the display (`F4`): now, the next 24 hours and the week, drawn and moving. It tells you up to an hour before it rains, the clock shows the temperature, and when it rains or snows outside it does so in the landscapes and cities too. Weather data by [Open-Meteo.com](https://open-meteo.com/) (CC BY 4.0), free for non-commercial use, no account; only the town you type in is sent there
- Better sound for radio and your own music (`E` twice): every song and station equally loud (measured like the streaming services do, -14 LUFS, remembered for the next time), songs that blend into each other (2 to 12 seconds), a bass that small speakers can play too, and space: wide, room or headphones. A limiter keeps it from distorting. Spotify and Apple Music play by themselves and are not changed
- Your phone as a remote control (`F2`): scan the code on the display, no app and no account. It looks like PEAK itself, shows the display live and has play, skip, a volume knob, winding, the six station keys (hold one to keep the station that plays), a heart for the song, your remembered songs, station search, your songs, lyrics and the sleep timer. It works only in the same Wi-Fi and only with the secret code; Windows asks once whether PEAK may be reached (choose private networks). The code has 16 letters (80 bits) and anybody who guesses wrong ten times in a minute is ignored for five minutes. By default the connection is not encrypted, so use it at home, not in a public Wi-Fi. *Settings* ▸ *Phone* ▸ *Encrypted connection* makes it private (https): nobody in the Wi-Fi can read the code or the commands. The phone warns once because the certificate is PEAK's own (iPhone: Details, then open the website); the certificate lives in `remote-cert.pfx` next to PEAK and must not be shared. Off until you press `F2`; `Del` on that page switches it off, the menu makes a new code that locks out all phones
- Words to sing along (`Y`), line by line in time with the song, from a `.lrc` file beside your music or from the free [LRCLIB](https://lrclib.net). Off until you agree: title and artist are sent there, and only while the words are open. `Up`/`Down` and `Enter` jump to a line; on the radio `Enter` says which line is sung now; `,` and `.` shift the words
- Look back (`U`): what you heard, your own charts of songs, artists and stations with arrows like in the hit parade, and how many hours it was. `Enter` plays it again; a song that was just on the radio comes back from the time machine. All of it stays in `history.txt` on your PC and can be switched off or deleted in the menu
- A real menu on the display with seven groups (now, radio, music, sound, picture, time and weather, settings), a line that explains every entry, and a search that understands other words and typing errors; housings and colors are shown live while you browse
- 35 housings in six groups (*Picture* ▸ *Housing*): silver, smoked chrome, carbon, walnut, brushed gold, piano black, mother of pearl, red metallic, midnight blue, racing green, chameleon paint, copper, white and black marble, leather, Damascus steel, and seventeen without any chrome: porcelain, jade, terrazzo, amber resin, mint enamel, clear violet, denim, birch plywood, billiard cloth, charred wood and the seven that live: lava (embers flare up), ocean (waves run up the beach), sunset (the light wanders over the sky), galaxy (turns slowly, changes its color, shooting stars pass), black opal (colors wander), neon glass (the tube breathes), fireflies (light up), to be switched off with *Picture* ▸ *Live housing*; also a second shape, the flat car radio of the nineties with smoked glass in black and silver; smoked chrome, carbon, Damascus steel and the car radio light their keys in the display color
- Plays your own music: folders, files, playlists, drag and drop
- Internet radio with search and favorites; a lost connection is joined again without a gap
- Soft change of stations: the old one plays on until the new one is heard, then they cross
- Time machine for the radio: pause the live program, rewind up to 30 minutes, return to live with one click
- Turkish song titles with their proper letters, even when the station sends them without
- Shuffle and repeat keys for your own music, and for players that allow it
- Ten band equalizer with presets for your own music and the radio
- Sleep timer, and an alarm clock that wakes you with a station, your own music or a tone
- Everything moves with the beat: palms, street lamps, lighthouse, fish and stars
- The song title comes back over the visualizers every now and then, each time with another movement
- 28 color themes, five of them in motion (northern lights, rainbow, dance floor, slow color change, lava), plus your own mixed color, nine start and nine end animations about the summit and the eagle, a sparing 60 or so frames per second, or as many as your screen shows if you want
- Updates itself from GitHub releases

## Updates

At every start PEAK asks GitHub for the latest release. If it is newer, it is downloaded, built
and installed in the background; your settings and clips stay. If anything fails, the old version
stays as it was. The new version runs from the next start (or use *Restart with ...* in the menu).

Turn this off with *Update by itself* in the menu, or check by hand with *Check
for updates*. In a `git clone` PEAK only tells you about a new version; use `git pull`.

An update runs the code published in this repository on your computer, so only install PEAK from
a source you trust.

## Original animations (optional)

PEAK can play the `.lkd` animations of [carozerra](https://github.com/youxufkhan/carozerra).
They are original car stereo animations, **not part of this project**, for private use only:

```
powershell -ExecutionPolicy Bypass -File tools\Get-Clips.ps1
```
