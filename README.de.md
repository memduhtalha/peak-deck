<p align="center">
  <img src="docs/img/banner.png" alt="PEAK, ein Retro-Autoradio für Windows" width="100%">
</p>

<h3 align="center">Ein Retro-Autoradio für deinen Windows-Desktop.</h3>

<p align="center">
Es zeigt auf einem leuchtenden Punktmatrix-Display, was Apple Music, Spotify oder ein anderer Player spielt,<br>
spielt Internetradio und deine eigene Musik und macht aus der Musik bewegte Bilder.
</p>

<p align="center">
  <a href="https://github.com/memduhtalha/peak-deck/releases/latest"><img src="https://img.shields.io/github/v/release/memduhtalha/peak-deck?color=c8102e&label=Version" alt="Neueste Version"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-2e3036" alt="Windows 10 | 11">
  <a href="#lizenz"><img src="https://img.shields.io/badge/Lizenz-MIT%20%2B%20CC%20BY--NC--ND-2e3036" alt="MIT + CC BY-NC-ND"></a>
</p>

<p align="center">
  <a href="#herunterladen"><b>Herunterladen</b></a> ·
  <a href="#höhepunkte">Höhepunkte</a> ·
  <a href="#galerie">Galerie</a> ·
  <a href="docs/MANUAL.de.md">Anleitung</a> ·
  <a href="README.md">English</a>
</p>

## Herunterladen

1. **PEAK-…-portable.zip** aus dem [neuesten Release](https://github.com/memduhtalha/peak-deck/releases/latest) laden.
2. Die ZIP-Datei ganz entpacken.
3. **PeakDeck.exe** starten.

Eine Installation gibt es nicht. Windows 10 (ab 2004) oder Windows 11. Weil das Programm nicht signiert ist, fragt Windows beim ersten Start eventuell nach: *Weitere Informationen* ▸ *Trotzdem ausführen*.

## Höhepunkte

<table>
  <tr>
    <td width="50%" valign="top"><img src="docs/img/now-playing.png" alt="Läuft gerade"><br><b>Läuft gerade</b><br>Titel, Interpret, Cover und Fortschritt aus jedem Player, mit Drehknopf für seine Lautstärke.</td>
    <td width="50%" valign="top"><img src="docs/img/visualizer.png" alt="Visualisierungen"><br><b>Visualisierungen</b><br>Spektrum, VU-Meter, Landschaften, Städte bei Nacht und kurze Filme im Takt der Musik.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/img/world-trip.png" alt="Weltreise"><br><b>Weltreise</b><br>Die Weltkugel ausrollen lassen, mit dem Flugzeug weiterfliegen, Stempel im Pass sammeln und Musik von dort hören.</td>
    <td width="50%" valign="top"><img src="docs/img/weather.png" alt="Wetter"><br><b>Wetter</b><br>Jetzt, die nächsten 24 Stunden und die Woche, gezeichnet und animiert.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/img/phone.png" alt="Handy als Fernbedienung"><br><b>Handy als Fernbedienung</b><br>Code scannen, und das Handy wird zur Fernbedienung mit Drehknopf, Senderspeichern und Herz. Ohne App, ohne Konto.</td>
    <td width="50%" valign="top"><img src="docs/img/lyrics.gif" alt="Mitsingen"><br><b>Mitsingen</b><br>Der Liedtext, Zeile für Zeile im Takt der Musik.</td>
  </tr>
</table>

## Funktionen

| Bereich | Was drin ist |
|---|---|
| **Player** | Apple Music, Spotify und alles, was Windows kennt: Warteliste, Suche, zuletzt gespielt |
| **Radio** | Tausende Sender mit dem Song, den sie gerade spielen, sechs Senderspeicher, sofortiges Umschalten, weniger Werbung beim Einschalten, schiefe Sender ausgeglichen, Zeitmaschine für 30 Minuten zurück |
| **Eigene Musik** | Ordner und Playlists, Equalizer, gleiche Lautstärke, weiche Übergänge |
| **Display** | Visualisierungen, Landschaften, Städte und Filme, eine Auto-Show durch alle; 28 Farben |
| **Design** | 16 Gehäuse, Mini-Modus mit oder ohne Tasten, auf Wunsch immer im Vordergrund |
| **Alltag** | Menü mit Suche, Symbol neben der Uhr, Tasten die überall gehen, deine Woche, Songs merken, Sleep-Timer, Wecker, Hörverlauf und Charts |
| **Sprache** | Deutsch und Englisch, folgt Windows |

Alles im Einzelnen steht in der [Anleitung](docs/MANUAL.de.md).

## Galerie

Beim **Senderwechsel** läuft eine kurze Geschichte aus den Bergen, während der neue Sender lädt.

<p align="center"><img src="docs/img/station-change.gif" alt="Sechs Animationen beim Senderwechsel" width="100%"></p>

<details>
<summary><b>16 Gehäuse</b></summary>
<br>
<img src="docs/img/housings.png" alt="16 Gehäuse">
</details>

<details>
<summary><b>Visualisierungen, Städte und mehr</b></summary>
<br>
<img src="docs/img/visualizers.png" alt="Visualizers">
</details>

<details>
<summary><b>Filme und Landschaften in Bewegung</b></summary>
<br>
<img src="docs/img/films.gif" alt="PEAK films">
<img src="docs/img/landscapes.gif" alt="Landscapes">
</details>

## Datenschutz

Kein Konto, kein Tracking. PEAK geht nur für das ins Netz, was du benutzt: zum Senderverzeichnis [radio-browser.info](https://www.radio-browser.info) und zum Sender selbst (für Songnamen auch zur Statusseite seines Servers oder zur Songliste von StreamTheWorld), zu [Open-Meteo](https://open-meteo.com/) für das Wetter (CC BY 4.0), zu [LRCLIB](https://lrclib.net) für Liedtexte, wenn du zustimmst, zur öffentlichen Musiksuche von Apple für Cover und Schreibweisen und zu GitHub für Updates. Dein Verlauf bleibt auf deinem PC.

## Selbst bauen

Reines C# 5, gebaut mit dem Compiler, der in Windows steckt:

```
Start.bat
```

`tools/portable.bat` baut die portable ZIP, `PeakDeck.exe --snapshot <Ordner>` erzeugt Testbilder. Die Gehäuse rendern `tools/faceplate.py`, `tools/skins.py` und `tools/looks.py`, `tools/pack.py` verpackt sie.

## Lizenz

Code: [MIT](LICENSE). Gestaltung (Gehäuse, Logo, Bilder): [CC BY-NC-ND 4.0](LICENSE-DESIGN.md), nicht veränderbar und nicht verkäuflich. Der Name PEAK und sein Logo bleiben vorbehalten, siehe [NAME.md](NAME.md). Unabhängiges Fanprojekt, ohne Verbindung zu Autoradio- oder Musikfirmen. Küstenlinien von [Natural Earth](https://www.naturalearthdata.com).
