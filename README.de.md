# PeakDeck

[English](README.md) | **Deutsch**

![peak](docs/logos/peak-silver-1.png)

Ein Retro-Autoradio für den Windows-Desktop. Es zeigt auf einem leuchtenden Punktmatrix-Display,
was Apple Music, Spotify oder ein anderer Player gerade spielt, mit lebendigen Visualisierungen
und einem Lautstärkeregler.

![Aktueller Titel](docs/screenshot-info.png)

![Gehäuse in Rauchchrom](docs/screenshot-dark.png)

![Menü auf dem Display](docs/menu.gif)

![Das Wetter](docs/weather.png)

![Die Weltreise](docs/worldtrip.png)

![Die Klang-Seite](docs/sound.png)

![Das Handy als Fernbedienung](docs/phone.png)

![Liedtexte zum Mitsingen](docs/lyrics.gif)

![Verlauf und Charts](docs/charts.png)

![Acht Gehäuse](docs/housings.png)

![Acht weitere Gehäuse](docs/housings-2.png)

![PEAK-Filme](docs/films.gif)

![Landschaften](docs/landscapes.gif)

![Equalizer](docs/screenshot-eq.png)

![Wecker](docs/screenshot-alarm.png)

## Funktionen

- Titel, Interpret, Cover und Fortschritt von allem, was Windows als Wiedergabe meldet
- Warteliste, Suche und zuletzt gespielt für Apple Music und Spotify
- Drehknopf für die Lautstärke des Players
- Visualisierungen, die nur den Player hören: zehn Spektrum-Stile, VU-Meter, Oszilloskop, Filme
- Der Songname baut sich immer wieder neu auf, auf 13 Arten: aus Schnee, als Anzeigetafel, per Laser, gebracht vom Adler oder vom Bergsteiger ...
- Anzeigen wechseln mit Auftritt: Lawine, Adlerflügel, Filmstreifen, ein Skifahrer schneidet das Bild durch ...
- Mini-Modus (`K`): nur das Display in einem schmalen Rahmen, für eine Ecke des Bildschirms. Bleibt im Vordergrund, rastet am Rand ein, die Tasten erscheinen mit der Maus
- Landschaften aus Musik (`J`): Alpen, Vulkan, Wüste, Sturmsee, Polarlicht, Palmenstrand, Wasserfälle, Mondbasis, Fuji, Gewitter, Drachenburg oder eine Rundreise durch alle
- Städte bei Nacht: Istanbul, New York, Tokio, Paris, London, Berlin oder eine Weltreise durch alle
- PEAK-Filme: vier kleine Geschichten rund um den Gipfel (Aufstieg mit Flagge, Abfahrt vor der Lawine, Adlerflug, Nachtfahrt über den Pass); sie beginnen auch von selbst, wenn drei Minuten keine Musik läuft (Menü: *Filme in Pausen*)
- Sparsam: Schnelle Monitore bekommen jedes zweite Bild, und PEAK malt gar nicht, solange ein anderes Fenster es verdeckt, der PC gesperrt oder der Monitor aus ist
- Eine Weltreise (`F6`): Die Weltkugel dreht sich, `Enter` hält sie irgendwo an und du hörst einen Radiosender von dort, dazu Uhrzeit und Wetter vor Ort. Mit `Links`/`Rechts` fliegst du zur nächsten Stadt, mit `Hoch`/`Runter` wählst du einen anderen Sender, mit `Esc` geht es zurück zu deiner Musik. 66 Städte, echte Tag- und Nachtseite
- Das Wetter auf dem Display (`F4`): jetzt, die nächsten 24 Stunden und die Woche, gezeichnet und animiert. PEAK sagt bis zu eine Stunde vorher Bescheid, wenn Regen kommt, die Uhr zeigt die Temperatur, und regnet oder schneit es draußen, dann auch in den Landschaften und Städten. Wetterdaten von [Open-Meteo.com](https://open-meteo.com/) (CC BY 4.0), kostenlos für nicht-kommerzielle Nutzung, ohne Konto; dorthin geht nur der Ort, den du eintippst
- Besserer Klang für Radio und eigene Musik (zweimal `E`): alle Songs und Sender gleich laut (gemessen wie bei den Streamingdiensten, -14 LUFS, und für das nächste Mal gemerkt), Songs, die ineinander übergehen (2 bis 12 Sekunden), ein Bass, den auch kleine Lautsprecher spielen, und Raumklang: breit, Raum oder Kopfhörer. Eine Sicherung verhindert Verzerrungen. Spotify und Apple Music spielen selbst und werden nicht verändert
- Dein Handy als Fernbedienung (`F2`): Code auf dem Display scannen, ohne App und ohne Konto. Es zeigt das Display live und hat Start, Weiter, Lautstärke, Spulen, Sendersuche, deine Songs, Liedtext und Sleep-Timer. Es geht nur im selben WLAN und nur mit dem geheimen Code; Windows fragt einmal, ob PEAK erreichbar sein darf (private Netzwerke wählen). Die Verbindung ist nicht verschlüsselt, also zu Hause benutzen und nicht im öffentlichen WLAN. Aus, bis du `F2` drückst; `Entf` auf dieser Seite schaltet es ab, im Menü gibt es einen neuen Code, der alle Handys aussperrt
- Liedtexte zum Mitsingen (`Y`), Zeile für Zeile im Takt, aus einer `.lrc`-Datei neben deiner Musik oder vom kostenlosen Dienst [LRCLIB](https://lrclib.net). Aus, bis du zustimmst: Titel und Künstler werden dorthin geschickt, und nur solange der Text offen ist. `Hoch`/`Runter` und `Enter` springen zu einer Zeile; im Radio sagt `Enter`, welche Zeile gerade läuft; `,` und `.` verschieben den Text
- Rückblick (`U`): was du gehört hast, deine eigenen Charts für Songs, Künstler und Sender mit Pfeilen wie in der Hitparade, und wie viele Stunden es waren. `Enter` spielt es noch einmal; ein Song, der gerade im Radio lief, kommt aus der Zeitmaschine zurück. Alles bleibt in `history.txt` auf deinem PC und lässt sich im Menü abschalten oder löschen
- Ein richtiges Menü auf dem Display mit sieben Kategorien (Radio, Musik, Klang, Anzeige, Design, Zeit, System); Gehäuse und Farben siehst du schon beim Blättern
- 16 Gehäuse (Menü: *Design*): Silber, Rauchchrom, Carbon, Walnussholz, gebürstetes Gold, Klavierlack, Perlmutt, Rot metallic, Mitternachtsblau, Racing-Grün, Chamäleon-Lack, Kupfer, weißer und schwarzer Marmor, Leder, Damaststahl; bei Rauchchrom, Carbon und Damaststahl leuchten die Tasten in der Displayfarbe
- Spielt deine eigene Musik: Ordner, Dateien, Playlists, per Ziehen und Ablegen
- Internetradio mit Suche und Favoriten, verbindet sich von selbst neu
- Reißt die Verbindung ab, spielt das Radio ohne Lücke weiter
- Weicher Senderwechsel: Der alte Sender läuft weiter, bis der neue zu hören ist, dann blendet PeakDeck über
- Zeitmaschine fürs Radio: Live-Programm anhalten, bis zu 30 Minuten zurückspulen, mit einer Taste zurück zu Live
- Türkische Songtitel mit den richtigen Buchstaben, auch wenn der Sender sie ohne schickt
- Tasten für Zufall und Wiederholen: für eigene Musik und für Player, die es erlauben
- Songerkennung für Sender, die keinen Titel anzeigen (braucht einen eigenen AudD-Schlüssel)
- Neun Start- und neun End-Animationen rund um Gipfel und Adler
- Equalizer mit zehn Reglern und Voreinstellungen für eigene Musik und Radio
- Sleep-Timer und Wecker, der mit einem Sender, eigener Musik oder einem Weckton weckt
- Alles bewegt sich im Takt: Palmen, Laternen, Leuchtturm, Fische und Sterne
- Der Songtitel kommt in den Animationen immer wieder ins Bild, jedes Mal mit einer anderen Bewegung
- 28 Farben, fünf davon in Bewegung (Polarlicht, Regenbogen, Tanzfläche, langsamer Farbwechsel, Lava), dazu eine selbst gemischte, Start- und End-Animationen, flüssig bis über 180 Bilder pro Sekunde
- Aktualisiert sich selbst über GitHub-Releases

## Bilder

| VU-Meter | Oszilloskop |
|---|---|
| ![VU-Meter](docs/screens/vu.png) | ![Oszilloskop](docs/screens/scope.png) |

| Gipfel | Kreis |
|---|---|
| ![Gipfel](docs/screens/peak.png) | ![Kreis](docs/screens/ring.png) |

| Istanbul | New York |
|---|---|
| ![Istanbul](docs/screens/istanbul.png) | ![New York](docs/screens/newyork.png) |

| Tokio | Paris |
|---|---|
| ![Tokio](docs/screens/tokyo.png) | ![Paris](docs/screens/paris.png) |

| London | Berlin |
|---|---|
| ![London](docs/screens/london.png) | ![Berlin](docs/screens/berlin.png) |

| Highway | Skyline-Fahrt |
|---|---|
| ![Highway](docs/screens/highway.png) | ![Skyline-Fahrt](docs/screens/skyline.png) |

| Tunnel | Delfine |
|---|---|
| ![Tunnel](docs/screens/tunnel.png) | ![Delfine](docs/screens/dolphins.png) |

| Wale | Quallen |
|---|---|
| ![Wale](docs/screens/whales.png) | ![Quallen](docs/screens/jellyfish.png) |

| Fischschwarm | Hyperraum |
|---|---|
| ![Fischschwarm](docs/screens/fish.png) | ![Hyperraum](docs/screens/hyperspace.png) |

| Neon-Gitter | Schallplatte |
|---|---|
| ![Neon-Gitter](docs/screens/neongrid.png) | ![Schallplatte](docs/screens/vinyl.png) |

| Kassette | CD |
|---|---|
| ![Kassette](docs/screens/cassette.png) | ![CD](docs/screens/cd.png) |

| Cover | Uhr |
|---|---|
| ![Cover](docs/screens/cover.png) | ![Uhr](docs/screens/clock.png) |

| Spektrum | Warteliste |
|---|---|
| ![Spektrum](docs/screens/spectrum.png) | ![Warteliste](docs/screenshot-queue.png) |

| Alpen | Einschalten: Zündung |
|---|---|
| ![Alpen](docs/screens/alps.png) | ![Zündung](docs/screens/ignition.png) |

| Einschalten: Gipfel | Ausschalten: Sonnenuntergang an der Hütte |
|---|---|
| ![Gipfel](docs/screens/start.png) | ![Sonnenuntergang an der Hütte](docs/screens/sunset.png) |

## Installation

Du brauchst Windows 10 (ab 2004) oder Windows 11. Sonst nichts: Gebaut wird das Programm mit dem
C#-Compiler, der in Windows steckt.

1. Beim [neuesten Release](https://github.com/memduhtalha/peak-deck/releases/latest) den Quellcode (ZIP) herunterladen und entpacken.
2. `Start.bat` doppelklicken. Beim ersten Start wird `PeakDeck.exe` gebaut.

## Bedienung

Du brauchst keine Tasten auswendig zu lernen. `Tab` (oder `MENU`) öffnet das Menü, und der Stern ganz links, der *Schnellzugriff*, führt zu Liedtext, Sendersuche, Weltreise, Wetter, Klang, Wecker, Verlauf und Handy. `DISP` wechselt zwischen Info, Film, Liedtext und Uhr.

Von den Buchstaben wirken nur `L` (Liste), `Y` (Liedtext), `D` (Anzeige), `F` (Sender merken), `K` (Mini-Modus) und `M` (stumm), damit ein falscher Griff nichts verstellt. Wer alle Buchstaben und Ziffern aus dieser Tabelle nutzen möchte, schaltet sie unter System ▸ Verhalten ▸ *Alle Buchstaben als Tasten* ein.

| Taste | Funktion |
|---|---|
| `1`-`9` | Visualisierung (nochmal drücken: Vollbild); `9` sind die Städte, `0` die PEAK-Filme |
| `J` | Landschaften; `V` wechselt zur nächsten |
| `V` | Nächster Stil |
| `Leertaste`, `←`, `→` | Play / Pause, voriger, nächster Titel |
| `←`, `→` oder die Skip-Tasten halten | Zurück- und vorspulen (wird schneller) |
| `↑`, `↓`, Mausrad | Lautstärke |
| `M`, `S` | Musik stumm, Player, eigene Musik oder Radio wechseln |
| `L`, `P` | Warteliste, Suche und zuletzt gespielt |
| `O` | Eigene Musik: Ordner öffnen |
| `X`, `R` | Zufall, Wiederholen (auch die zwei kleinen Tasten neben Zurück und Weiter) |
| `E` | Equalizer; zweimal: die Klang-Seite |
| `F4` | Das Wetter |
| `F6` | Weltreise |
| `F5` | Den laufenden Song in Apple Music suchen, auch aus dem Radio |
| `Z`, `W` | Sleep-Timer, Wecker stellen |
| `A` | Automodus: wechselt die Visualisierung von selbst und zeigt immer den Song |
| `H` | Welcher Song läuft im Radio? |
| `Q`, `Rücktaste` | Radio: diesen Song von vorn, zurück zu Live |
| `Umschalt` + `←`, `→` | 10 Sekunden zurück oder vor |
| `Tab` | Menü auf dem Display |
| `Strg+Z` | Letzte Änderung am Aussehen rückgängig machen |
| `F1` | Hilfe auf dem Display: alle Tasten |
| `F2` | Handy verbinden (`Enter` = fertig, `Entf` = aus) |
| `Y` | Liedtext (`Hoch`/`Runter`, `Enter` = hinspringen, `,` `.` = später, früher) |
| `U` | Rückblick: Verlauf, Charts, Bilanz (Pfeile = Seite, `Tab` = Zeitraum) |
| `D`, `C` | Anzeigemodus, Farbe |
| `I` | Songtitel in den Animationen: alle 20 (Standard), 45 oder 90 Sekunden, nur bei neuem Song, immer, nie |
| `Pos1` | Standardanzeige: der Song mit Spektrum (damit startet PeakDeck) |
| `+`, `-`, unten rechts ziehen | Fenstergröße |
| `K` oder Doppelklick | Mini-Modus ein und aus (Größe dort mit `+`, `-` oder `Strg` + Mausrad) |
| `T` oder die Pin-Taste | Overlay: bleibt über anderen Fenstern |
| `Esc` zweimal | Ausschalten (noch einmal: End-Animation überspringen) |

Am Radio selbst: Drehknopf drehen für die Lautstärke, drücken für stumm. `VIS` zeigt die nächste
Visualisierung, gehalten wechselt es den Stil (zum Beispiel Wale statt Delfine). `EQ` öffnet
den Equalizer, gehalten wechselt es die Voreinstellung.

Mit `MENU` oder `Tab` öffnest du das Menü auf dem Display. Blättern mit Mausrad, Pfeiltasten oder Maus,
auswählen mit `Enter` oder Klick, zurück mit Rechtsklick, der Taste *Zurück* unter dem Display, `MENU` oder `Esc`. Das Mausrad blättert in dem, was auf dem Display steht; über dem Knopf und dem Gehäuse ist es immer die Lautstärke. Ein Rechtsklick auf das Gehäuse zeigt dieselben Punkte als Schnellmenü.
Die Sprache richtet sich nach Windows (Deutsch oder Englisch), ändern kannst du sie unter System, *Language / Sprache*. Geht etwas schief, schreibt PEAK es in `crash.txt` neben dem Programm; die Datei bleibt auf deinem PC.

## Eigene Musik

Zieh Songs, Ordner oder Playlists auf das Radio, oder drück `O` und wähle einen Ordner.

- Spielt MP3, M4A, FLAC, WAV, WMA, OGG und Opus, mit Titel und Cover aus den Dateien.
- `LIST` zeigt die Songs, `SEARCH` findet einen, `Entf` nimmt ihn aus der Liste (die Datei bleibt).
- Die kleinen Tasten links und rechts neben Zurück und Weiter (oder `X` und `R`) sind Zufall und
  Wiederholen. Sie leuchten, solange sie an sind; Wiederholen wechselt von allen Songs zu diesem Song zu aus.
- Läuft deine Musik schon, kommen abgelegte Songs ans Ende der Liste. *Eigene Musik > Playlists* speichert die Liste (`.m3u8`).
- PeakDeck merkt sich Liste, Song und Stelle.

## Equalizer

`EQ` oder `E` zeigt zehn Regler von 32 Hz bis 16 kHz. Du stellst sie mit der Maus, dem Mausrad oder den
Pfeiltasten. Die Pfeile neben dem Namen (oder `Tab`) wechseln die Voreinstellung, `Enter` schaltet den Equalizer an und aus.

Er wirkt bei eigener Musik und beim Internetradio. Apple Music und Spotify spielen in ihren eigenen
Programmen, dort kann PeakDeck den Klang nicht verändern.

## Sleep-Timer und Wecker

**Sleep-Timer:** `Z` schaltet durch 15, 30, 45, 60, 90 und 120 Minuten und wieder aus. Die Uhr-Ansicht zeigt, wie lange
es noch dauert. In den letzten 30 Sekunden wird die Musik leiser, dann pausiert sie und PeakDeck geht aus.
Ist der Wecker an, bleibt stattdessen die Uhr gedimmt stehen. `Z` beim Leiserwerden gibt dir 15 Minuten mehr.

**Wecker:** `W` drücken oder `DISP` halten. Die Uhrzeit tippst du ein (`0` `7` `3` `0`) oder stellst sie mit
Mausrad, Klick oder Pfeiltasten. `Enter` schaltet den Wecker an und aus. Tage, Klang und Lautstärke stehen auch im Menü unter *Wecker*.

- Wenn er klingelt: `Leertaste` = aus, `Z`, ein Klick aufs Display oder ein Druck auf den Drehknopf = 10 Minuten schlummern.
- Die Musik wird in 30 Sekunden lauter. Antwortet der Sender nicht, kommt nach etwa 12 Sekunden der Weckton.
- Ist Windows stummgeschaltet oder leiser als 25 %, stellt der Wecker es auf mindestens 25 %.
- **PeakDeck muss laufen und der PC an oder im Standby sein.** Aus dem Standby weckt er den PC nur, wenn Windows es in den
  Energieoptionen erlaubt (*Zeitgeber zur Aktivierung zulassen*). Einen heruntergefahrenen PC kann er nicht starten.

## Internetradio

`SRC` drücken, bis im Display RADIO steht, oder im Menü *Radio* wählen. Deine Musik pausiert solange.

- `LIST` zeigt die Sender, Favoriten zuerst. `SEARCH` findet Sender nach Name, Musikrichtung oder Land:
  `kral`, `jazz`, `türkei rock`.
- `F` merkt einen Sender (oder `LIST` halten), `Strg`+`1`-`9` ruft Favoriten auf, die Skip-Tasten gehen durch die Liste, aus der du den Sender gewählt hast.
- Im Menü gibt es Sender nach Land und Musikrichtung.

PeakDeck holt die Sender selbst und hält einige Sekunden Programm als Reserve, bis zu einer halben
Minute, wenn der Sender es hergibt. Bricht die Verbindung ab, verbindet es sofort neu und spielt genau
an der Stelle weiter. Dauert das länger, als die Reserve reicht, verbindet sich PeakDeck von selbst neu und versucht es, bis der Sender wieder da ist.

**Senderwechsel.** Der alte Sender spielt, bis vom neuen der erste Ton kommt, dann gehen beide ineinander über. Auf dem
Display läuft dabei eine Senderskala. Antwortet der neue Sender zehn Sekunden lang nicht, bleibt PeakDeck beim alten.

**Zeitmaschine.** PeakDeck behält die letzten 30 Minuten des Senders im Arbeitsspeicher, ab dem Moment, in dem du ihn einschaltest.

- `Leertaste` hält das Programm an, später geht es genau dort weiter.
- `←` oder die Zurück-Taste halten spult zurück, `→` spult vor. Auf dem Display läuft dabei eine Kassette und zeigt, wie
  weit du zurück bist und wie spät es da war. Ein Klick auf den Balken unten springt direkt an eine Stelle.
- `Q` spielt den Song von vorn, wenn der Sender seine Titel mitschickt und du beim Anfang schon dabei warst.
- `Rücktaste` oder ein Klick auf *LIVE* bringt dich zurück ins laufende Programm.

In der Pause lädt PeakDeck weiter, bis der Speicher voll ist. Beim Senderwechsel und beim Ausschalten wird alles verworfen,
auf die Festplatte kommt nichts. Bei einigen wenigen Sendern, die nur Windows selbst abspielen kann, geht das Spulen nicht.

**Welcher Song ist das?** PeakDeck zeigt den Titel, wenn der Sender ihn mitschickt. Bei KRAL FM und
KRAL POP fragt es die Webseite des Senders. Für alle anderen gibt es die Songerkennung. Sie ist aus, bis du
sie einrichtest: `H` drücken, bei [AudD](https://audd.io/) einen Zugangsschlüssel (API-Token) holen und
einfügen. Danach erkennt PeakDeck die Songs von selbst, mit etwa einer Abfrage pro Song, oder wenn du `H`
drückst. Die ersten 300 Abfragen sind kostenlos, danach verlangt AudD Geld dafür. Pro Abfrage gehen
11 Sekunden vom Radioprogramm an AudD, nie dein Mikrofon. Der Schlüssel liegt verschlüsselt auf deinem PC.

Viele türkische Sender schicken ihre Titel ohne türkische Buchstaben. PeakDeck holt dann die richtige
Schreibweise (und das Cover) aus der öffentlichen Musiksuche von Apple; gesendet werden nur Interpret und Titel.

Die Sender kommen aus dem freien Verzeichnis [radio-browser.info](https://www.radio-browser.info). Die Küsten der Weltkugel kommen von [Natural Earth](https://www.naturalearthdata.com) (gemeinfrei). PeakDeck
schickt dorthin deinen Suchtext und den gewählten Sender und verbindet sich direkt mit dem Sender, den du hörst.

## Updates

Bei jedem Start fragt PeakDeck bei GitHub nach dem neuesten Release. Ist es neuer, wird es im
Hintergrund heruntergeladen, gebaut und installiert; Einstellungen und Clips bleiben erhalten.
Geht etwas schief, bleibt die alte Version, wie sie war. Die neue Version läuft ab dem nächsten
Start (oder sofort über *Neu starten* im Menü).

Abschalten lässt sich das im Menü mit *Updates automatisch installieren*, von Hand suchen mit
*Nach Updates suchen*. In einem `git clone` meldet PeakDeck nur die neue Version; dort `git pull`
benutzen.

Ein Update führt den in diesem Repository veröffentlichten Code auf deinem Rechner aus.
Installiere PeakDeck deshalb nur aus einer Quelle, der du vertraust.

## Original-Animationen (optional)

PeakDeck kann die `.lkd`-Animationen von [carozerra](https://github.com/youxufkhan/carozerra)
abspielen. Das sind Original-Animationen eines Autoradios, sie sind **nicht Teil dieses Projekts**
und nur für den privaten Gebrauch:

```
powershell -ExecutionPolicy Bypass -File Get-Clips.ps1
```

## Entwicklung

Reines C# 5 in `src/`, gebaut mit `Start.bat build`. `tools/faceplate.py` rendert die Frontblende,
`tools/skins.py` die anderen Materialien (Python mit numpy, scipy, pillow). `PeakDeck.exe --snapshot <Ordner>` erzeugt Testbilder.

Neue Version veröffentlichen: Zahl in `VERSION` erhöhen, bei einem Fork `Repository` in
`src/Updater.cs` anpassen, pushen und auf GitHub ein Release mit dem Tag `v` + Zahl anlegen
(z. B. `v1.1.0`).

## Hinweise

Apple Music und Spotify haben unter Windows keine öffentliche Schnittstelle für Warteliste und
Lautstärke. PeakDeck bedient deshalb ihre Fenster über UI Automation. Eine neue App-Version kann
das kaputt machen.

Unabhängiges Fanprojekt, ohne Verbindung zu Autoradio- oder Musikfirmen.
[MIT-Lizenz](LICENSE).
