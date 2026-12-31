# <img src="docs/images/ninepins.png" alt="" width="48" align="top"> NinePins

![Lizenz: MIT](https://img.shields.io/badge/Lizenz-MIT-blue)
![Windows und Linux](https://img.shields.io/badge/l%C3%A4uft%20auf-Windows%20%C2%B7%20Linux-blue)
![Status: in Entwicklung](https://img.shields.io/badge/Status-in%20Entwicklung-orange)
![.NET 10](https://img.shields.io/badge/.NET-10-512bd4)
![C#](https://img.shields.io/badge/C%23-512bd4)
![XAML](https://img.shields.io/badge/XAML-512bd4)

**Spielberichte fürs Kegeln – einfach am PC auf der Kegelbahn.**
*Match reports for German nine-pin bowling – [English developer information below](#development).*

NinePins ist eine Desktop-Anwendung für Windows und Linux, mit der Mannschaftsführer den
Spielbericht eines Kegelspiels erfassen. Ziel ist es, Excel für die
Spielberichte zu ersetzen und die Bedienung deutlich einfacher zu machen.

> **Stand:** in Entwicklung. Es gibt noch **keine fertige Version zum Herunterladen**.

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
