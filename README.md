<p align="center">
  <img src="docs/img/banner.png" alt="PEAK, a retro car radio for Windows" width="100%">
</p>

<h3 align="center">A retro car radio for your Windows desktop.</h3>

<p align="center">
It shows what Apple Music, Spotify or any other player is playing on a glowing dot-matrix display,<br>
plays internet radio and your own music, and turns the music into moving pictures.
</p>

<p align="center">
  <a href="https://github.com/memduhtalha/peak-deck/releases/latest"><img src="https://img.shields.io/github/v/release/memduhtalha/peak-deck?color=c8102e&label=release" alt="Latest release"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-2e3036" alt="Windows 10 | 11">
  <a href="#license"><img src="https://img.shields.io/badge/license-MIT%20%2B%20CC%20BY--NC--ND-2e3036" alt="MIT + CC BY-NC-ND"></a>
</p>

<p align="center">
  <a href="#download"><b>Download</b></a> ·
  <a href="#highlights">Highlights</a> ·
  <a href="#gallery">Gallery</a> ·
  <a href="docs/MANUAL.md">Manual</a> ·
  <a href="README.de.md">Deutsch</a>
</p>

## Download

1. Get **PEAK-…-portable.zip** from the [latest release](https://github.com/memduhtalha/peak-deck/releases/latest).
2. Unpack it completely.
3. Start **PeakDeck.exe**.

There is nothing to install. Windows 10 (2004 or newer) or Windows 11. Because the program is not signed, Windows may ask on the first start: choose *More info* ▸ *Run anyway*.

## Highlights

<table>
  <tr>
    <td width="50%" valign="top"><img src="docs/img/now-playing.png" alt="Now playing"><br><b>Now playing</b><br>Title, artist, cover and progress from any player, with a knob for its volume.</td>
    <td width="50%" valign="top"><img src="docs/img/visualizer.png" alt="Visualizers"><br><b>Visualizers</b><br>Spectrum, VU meters, landscapes, city nights and short films that move with the music.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/img/world-trip.png" alt="World trip"><br><b>World trip</b><br>Let the globe roll out, fly on by plane, collect stamps in your passport and hear music from there.</td>
    <td width="50%" valign="top"><img src="docs/img/weather.png" alt="Weather"><br><b>Weather</b><br>Now, the next 24 hours and the week, drawn and moving.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/img/phone.png" alt="Phone remote"><br><b>Phone remote</b><br>Scan the code and your phone becomes the remote, with a knob, station keys and a heart. No app, no account.</td>
    <td width="50%" valign="top"><img src="docs/img/lyrics.gif" alt="Sing along"><br><b>Sing along</b><br>The words of the song, line by line in time with the music.</td>
  </tr>
</table>

## Features

| Area | What you get |
|---|---|
| **Players** | Apple Music, Spotify and everything Windows knows about: queue, search, recently played |
| **Radio** | Thousands of stations with the song they play, six station memories, instant switching, fewer ads at tune-in, lopsided stations evened out, time machine to rewind 30 minutes |
| **Own music** | Folders and playlists, equalizer, equal loudness, crossfade |
| **Display** | Visualizers, landscapes, cities and films, an auto show through all of them; 28 color themes |
| **Design** | Sixteen housings, mini mode with or without keys, stays on top if you like |
| **Everyday** | A menu you can search, tray icon, global keys, your week, keep songs, sleep timer, alarm clock, listening history and charts |
| **Language** | English and German, follows Windows |

Everything in detail is in the [manual](docs/MANUAL.md).

## Gallery

**Changing the station** tells a short story from the mountains while the new one loads.

<p align="center"><img src="docs/img/station-change.gif" alt="Six station change animations" width="100%"></p>

<details>
<summary><b>Sixteen housings</b></summary>
<br>
<img src="docs/img/housings.png" alt="Sixteen housings">
</details>

<details>
<summary><b>Visualizers, cities and more</b></summary>
<br>
<img src="docs/img/visualizers.png" alt="Visualizers">
</details>

<details>
<summary><b>Films and landscapes in motion</b></summary>
<br>
<img src="docs/img/films.gif" alt="PEAK films">
<img src="docs/img/landscapes.gif" alt="Landscapes">
</details>

## Privacy

No account, no tracking. PEAK goes online only for what you use: the radio directory [radio-browser.info](https://www.radio-browser.info) and the station itself (for song names also its server's status page or the StreamTheWorld song list), [Open-Meteo](https://open-meteo.com/) for the weather (CC BY 4.0), [LRCLIB](https://lrclib.net) for lyrics if you agree, Apple's public music search for covers and spelling, and GitHub for updates. Your history stays on your PC.

## Build from source

Plain C# 5, built by the compiler that comes with Windows:

```
Start.bat
```

`tools/portable.bat` makes the portable ZIP, `PeakDeck.exe --snapshot <folder>` renders test pictures. The housings are rendered by `tools/faceplate.py`, `tools/skins.py` and `tools/looks.py` and packed by `tools/pack.py`.

## License

Code: [MIT](LICENSE). Design (housings, logo, pictures): [CC BY-NC-ND 4.0](LICENSE-DESIGN.md), not to be changed or sold. The name PEAK and its logo are reserved, see [NAME.md](NAME.md). An independent fan project, not affiliated with any car audio or music company. Coastlines by [Natural Earth](https://www.naturalearthdata.com).
