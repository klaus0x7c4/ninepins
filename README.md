# <img src="docs/images/ninepins.png" alt="" width="48" align="top"> NinePins

![Lizenz: MIT](https://img.shields.io/badge/Lizenz-MIT-blue)
![Windows und Linux](https://img.shields.io/badge/l%C3%A4uft%20auf-Windows%20%C2%B7%20Linux-blue)
![Status: Beta](https://img.shields.io/badge/Status-Beta-orange)
![.NET 10](https://img.shields.io/badge/.NET-10-512bd4)
![C#](https://img.shields.io/badge/C%23-512bd4)
![XAML](https://img.shields.io/badge/XAML-512bd4)

**Spielberichte fürs Kegeln – einfach am PC auf der Kegelbahn.**
*Match reports for German nine-pin bowling – [English developer information below](#development).*

NinePins ist eine Desktop-Anwendung für Windows und Linux, mit der Mannschaftsführer den
Spielbericht eines Kegelspiels erfassen. Ziel ist es, Excel für die
Spielberichte zu ersetzen und die Bedienung deutlich einfacher zu machen.

> **Stand:** Beta-Version zum Ausprobieren. Sie ist benutzbar, kann aber noch Fehler enthalten.
> [Herunterladen](#herunterladen-und-starten) · [Rückmeldung geben](#fehler-und-wünsche-melden)

![Startseite mit großen Kacheln und den letzten Spielberichten](docs/images/startpage.png)

## Funktionen

- **Stammdaten** einmal anlegen: Vereine, Mannschaften, Spieler, Ligen, Saisons, Altersklassen
- **Spielbericht** beginnen, unterbrechen, fortsetzen und abschließen
- **Schnelle Ergebniseingabe** mit der Tastatur: Volle, Gesamt und Fehlwürfe je Bahn; Abräumen,
  Satzpunkte und Mannschaftspunkte werden berechnet
- **Wurfsysteme:** 120 Wurf (4 oder 6 Spieler), 100 und 200 Wurf
- **Spielbericht drucken**, auch mehrfach, oder als PDF speichern
- **Abrechnungsblatt drucken** zum Übertragen des Schreibstreifens der Automaten
- **Mannschaftsaufstellung drucken** zum Unterschreiben vor dem Spiel
- **Auswechslungen, Aushilfen und Sudden Victory** im Pokal
- **Live-Anzeige** in einem zweiten Fenster für Beamer oder zweiten Bildschirm
- **Deutsch und Englisch**, umschaltbar im laufenden Programm
- **Lokal:** alle Daten bleiben auf dem eigenen PC, ohne Konto und ohne Internet

![Ergebniseingabe: Volle, Gesamt und Fehlwürfe je Satz](docs/images/results_form.png)

![Live-Anzeige für Beamer oder zweiten Bildschirm](docs/images/liveview.png)

## Herunterladen und starten

Auf der [Download-Seite](https://github.com/klaus0x7c4/ninepins/releases) bei der obersten Version unter
*Assets* die passende Datei herunterladen:

| PC | Datei |
|---|---|
| Windows 10 oder 11 (64 Bit) | `NinePins-…-win-x64-setup.exe` (empfohlen) |
| Windows ohne Installation, z. B. vom USB-Stick | `NinePins-…-win-x64-portable.zip` |
| Linux (64 Bit, x64) | `NinePins-…-linux-x64-portable.tar.gz` |

> **Hinweis:** Die Datei für die Installation (`…-setup.exe`) gibt es erst ab der nächsten Version. Bis dahin unter
> Windows die Version ohne Installation verwenden.

NinePins braucht keine Administratorrechte, auch nicht für die Installation.

**Windows mit Installation**

Wer bisher die portable Version verwendet, übernimmt seine Daten **vor** der Installation: NinePins beenden, in die
Adresszeile des Explorers `%LocalAppData%` eingeben, dort den Ordner `NinePins` anlegen und den **Inhalt** des
bisherigen Ordners `NinePinsData` hineinkopieren.

1. Die heruntergeladene Datei starten. Meldet Windows *Der Computer wurde durch Windows geschützt*, weil NinePins
   nicht signiert ist, auf *Weitere Informationen* und *Trotzdem ausführen* klicken. Das gilt nur für Dateien von
   der Download-Seite oben.
2. Den Anweisungen folgen. NinePins wird für das angemeldete Windows-Konto installiert und steht danach im Startmenü.

**Windows ohne Installation**

1. Die heruntergeladene Datei mit der rechten Maustaste anklicken und *Alle extrahieren* wählen. Der Zielordner
   darf nicht unter *Programme* liegen, weil NinePins dort nichts speichern kann.
2. Im entpackten Ordner `NinePins` das Programm `NinePins.exe` starten.
3. Meldet Windows beim ersten Start *Der Computer wurde durch Windows geschützt*, wie oben vorgehen.

**Linux**

1. Das Archiv entpacken, zum Beispiel mit `tar -xzf NinePins-…-linux-x64-portable.tar.gz`.
2. Im Ordner `NinePins` das Programm `NinePins` starten.
3. Öffnet sich kein Fenster, fehlen meist Bibliotheken des Systems: ICU, X11 und fontconfig. Unter Debian und
   Ubuntu sind das die Pakete `libicu…` (die Nummer hängt von der Version ab), `libx11-6`, `libice6`, `libsm6`
   und `libfontconfig1`.

## Daten sichern

Alle Daten liegen in einem Ordner, der beim ersten Start entsteht:

| Version | Datenordner |
|---|---|
| Windows mit Installation | `%LocalAppData%\NinePins` (so in die Adresszeile des Explorers eingeben) |
| ohne Installation, Linux | `NinePinsData` neben dem Startprogramm |

- **Sichern:** NinePins beenden und den Datenordner kopieren, zum Beispiel auf einen USB-Stick. Er
  enthält auch persönliche Daten der Spieler, die Kopie also sicher aufbewahren.
- **Deinstallieren:** Die Daten bleiben erhalten. Wer sie nicht mehr braucht, löscht danach den Datenordner.
- **Ohne Installation nicht ändern:** Die Datei `portable.txt` nicht löschen, umbenennen oder verschieben. Ohne sie verwendet
  NinePins einen anderen Datenordner, und die bisherigen Spielberichte werden nicht angezeigt.

## Neue Version einspielen

**Mit Installation:** den Datenordner zur Sicherheit kopieren, dann das neue Setup herunterladen und starten. Es
ersetzt die bisherige Version, die Daten bleiben erhalten.

**Ohne Installation:**

1. NinePins beenden und den Ordner `NinePinsData` zur Sicherheit kopieren.
2. Die neue Version herunterladen und in einen **anderen** Ordner entpacken.
3. Im **bisherigen** Ordner den Ordner `app` und das Startprogramm (`NinePins.exe`, unter Linux `NinePins`)
   löschen und beides aus dem neuen Ordner dorthin kopieren.
4. NinePins wie gewohnt im bisherigen Ordner starten. Der Ordner `NinePinsData` bleibt unverändert.

## Was noch nicht geht

- **Ergebnisdienst:** Spielberichte lassen sich noch nicht zum Ergebnisdienst eines Verbands (z. B. des TKV)
  hochladen. Dafür ist weiterhin der bisherige Weg nötig, zum Beispiel die Excel-Vorlage des Verbands.
- **Spieler löschen:** Spieler, die schon verwendet werden, zum Beispiel in einem Spielbericht, lassen sich nur
  archivieren, nicht löschen.
- **Neue Versionen** meldet NinePins nicht von selbst. Bitte ab und zu auf der Download-Seite nachsehen.

## Fehler und Wünsche melden

- **E-Mail:** [ninepins@ksc-schmoelln.de](mailto:ninepins@ksc-schmoelln.de)
- **Mit GitHub-Konto:** [Issue anlegen](https://github.com/klaus0x7c4/ninepins/issues/new/choose). Issues sind öffentlich,
  deshalb dort bitte **keine** Spielberichte, Namen, Geburtsdaten oder Passnummern, auch nicht auf
  Bildschirmfotos.

Hilfreich sind eine kurze Beschreibung (was wurde gemacht, was ist passiert?), ein Bildschirmfoto und die
Support-Informationen: in NinePins unten im Fenster auf die Versionsnummer klicken, bei *Support-Informationen*
*Kopieren* wählen und in die Nachricht einfügen. Sie enthalten keine persönlichen Daten.

Zeigt NinePins eine Fehlermeldung an, bitte auch die Details (*Details kopieren*) oder die genannten
Protokolldateien mitschicken, aber **nur per E-Mail**: Sie können Namen enthalten, zum Beispiel den
Windows-Benutzernamen in einem Dateipfad. Daten von Spielern bitte auch per E-Mail nur dann schicken, wenn es für
den Fehler nötig ist.

NinePins ist ein privates Projekt und kein offizielles Programm eines Vereins oder Verbands.

---

## Development

### Build and run

Requires the [.NET 11 SDK](https://dotnet.microsoft.com/download) (set in `global.json`) and the .NET 10
runtime, as the app targets .NET 10.

```
dotnet build NinePins.slnx
dotnet test NinePins.slnx
dotnet run --project src/NinePins.Desktop
```

Started this way, the app keeps its data in `build/data/`.

### Where the data is stored

Database and logs of an installed app are in the per-user folder
(`%LOCALAPPDATA%\NinePins` on Windows, `~/.local/share/NinePins` on Linux).
For **portable mode**, put a file `portable.txt` next to the executable, or set the environment
variable `NINEPINS_DATA_DIR` ([ADR-0019](docs/adr/0019-portable-mode.md)).

### Technology

C# / .NET 10, [Avalonia UI](https://avaloniaui.net/) (MVVM), SQLite with NHibernate and
FluentMigrator.

### Documentation

- [Vision and scope](docs/requirements/vision.md)
- [Game systems and scoring rules](docs/requirements/game-systems.md)
- [Glossary German ↔ English](docs/glossary.md)
- [Roadmap](docs/planning/roadmap.md)
- [Architecture decision records](docs/adr/)

## License

[MIT](LICENSE.txt). Third-party components and fonts keep their own licenses, see
[ThirdPartyLicenses](src/NinePins.Desktop/Assets/ThirdPartyLicenses/).

NinePins is a private project and not affiliated with any bowling association.
