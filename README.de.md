# The Planet Crafter Dedicated Server für Windows und Linux – PCDS Enhanced

**[0.9.0 Beta 1](https://github.com/t8ls/pcds-enhanced/releases/tag/v0.9.0-preview.8)** · [Projektseite](https://t8ls.github.io/pcds-enhanced/de/) · [Neueste Version](https://github.com/t8ls/pcds-enhanced/releases/latest) · [Problem melden](https://github.com/t8ls/pcds-enhanced/issues/new)

[English](README.md) · **Deutsch** · [Français](README.fr.md) · [Windows x64 ZIP](https://github.com/t8ls/pcds-enhanced/releases/download/v0.9.0-preview.8/pcds-enhanced-0.9.0-preview.8-windows-x64-tpc2.210-steam27444506.zip) · [Linux x86_64 ZIP](https://github.com/t8ls/pcds-enhanced/releases/download/v0.9.0-preview.8/pcds-enhanced-v0.9.0-preview.8-tpc2.210-steam27444506-g6d1d53df914c-linux-x86_64.zip) · [Testberichte und Fragen](https://github.com/t8ls/pcds-enhanced/issues/9)

Ein Community-Fork von [Planet Crafter Dedicated Server (PCDS)](https://github.com/perara/planet-crafter-dedicated-server) für eine gemeinsame Welt, die erreichbar bleibt, wenn der ursprüngliche Host das Spiel schließt. Die Beta zielt auf **The Planet Crafter 2.210** (Steam-Build **27444506**). Mitspieler nutzen den **unveränderten Steam-Client**.

Beta 1 ist der unveränderte Preview-8-Build. Wer Preview 8 nutzt, braucht kein Update. Der Betreiber hat erfolgreiche Praxistests bestätigt, zuletzt auf Prime. Automatisierte Tests deckten sieben Planeten ab.

## Warum es den Fork gibt

Wir wollten, dass Freunde in dieselbe Welt zurückkehren können, ohne auf den Spieler zu warten, der sie gestartet hat. Beim Spielen fiel schnell auf, worauf es ankommt: Algen sollen wachsen, Drohnen liefern, Rover landen und beide Spieler sollen dieselbe Welt sehen. Darauf konzentriert sich PCDS Enhanced. Der Betrieb des Servers soll dabei möglichst einfach bleiben.

## Was sich im Koop ändert

| Bereich | Was ihr im Spiel merkt |
| --- | --- |
| **Wasser und Ernte** | Korrigierte Wasseroberflächen auf Prime, Skeo und Toxicity helfen Algengeneratoren, tatsächlich erntbare Algen zu erzeugen, statt bei 100 % ohne Ernte zu stehen. |
| **Tiere und Fahrzeuge** | Eingesetzte Tiere erscheinen zügig am Tierheim. Bewegungsdaten gezüchteter Tiere werden an andere Spieler weitergeleitet. Neu eingesetzte Rover fallen zu Boden, ohne dass erst jemand einsteigen muss. |
| **Logistik und Inventar** | „Alles geben“ beachtet die Filter von Maschinen wie dem Gensequenzer. Unpassende Zutaten sollen nicht in einem unsichtbaren Inventar verschwinden. |
| **Bauen** | Wenn das Verbinden zweier Habitatmodule eine gebaute Tür oder ein Fenster entfernt, erstattet der Server das Material. |
| **Planetenregeln** | Serverkorrekturen für DLC-Reiseziele und Fortschritt sorgen dafür, dass Regeln einer Welt nicht versehentlich auf einer anderen greifen. |

Die Änderungen laufen auf dem Server. Rezepte, Planeten und der normale Spielfortschritt sollen sich weiterhin wie im Original anfühlen. Speicherintervall und Verhalten ohne Spieler gehören in die Servereinstellungen, nicht in Client-Patches.

## Bestehende Spielstände

Testet mit einer **Kopie** eures Vanilla-Spielstands und behaltet das Original als Sicherung. Nutzt einen separaten Datenordner für den Server. Das erfolgreiche Öffnen eines Spielstands zeigt noch nicht, dass er nach dem Weiterspielen auf dem Server wieder im Originalspiel funktioniert. Import und Rückweg werden separat geprüft.

## Einen Server für die 2.210-Beta starten

Wählt das Paket für den **Rechner, der den Server hostet**. Mitspieler treten in beiden Fällen mit dem normalen Steam-Client und passendem Spiel-Build bei.

| Weg | So geht’s los |
| --- | --- |
| **Windows x64, natives portables ZIP** | [Windows x64 ZIP](https://github.com/t8ls/pcds-enhanced/releases/download/v0.9.0-preview.8/pcds-enhanced-0.9.0-preview.8-windows-x64-tpc2.210-steam27444506.zip). In einen beschreibbaren Ordner entpacken und `PCDS-Launcher.exe` öffnen. Steam-Spielordner und getrennten Datenordner wählen, eine Testwelt anlegen oder eine JSON-Kopie importieren, dann starten und den Joincode kopieren. Ohne WSL, Docker oder VM. |
| **Linux x86_64, natives Release** | [Linux x86_64 ZIP](https://github.com/t8ls/pcds-enhanced/releases/download/v0.9.0-preview.8/pcds-enhanced-v0.9.0-preview.8-tpc2.210-steam27444506-g6d1d53df914c-linux-x86_64.zip). Auf dem Linux-Host entpacken und `bash pcds-setup.sh` starten. Für glibc ab 2.35, optional mit Systemdienst. Siehe [Linux-Installation und Upgrade](INSTALL.de.md). |
| **Lokale Entwicklungs-VM** | Nur für Entwicklung und isolierte Tests. Sie ist kein Installationsweg und in keinem Download enthalten. Siehe [Entwicklung und Plattformen](docs/platforms-and-development.md). |

**Windows braucht:** Windows x64, .NET Framework 4.8, die Microsoft Visual C++ x64-Laufzeit und das passende Spiel aus der eigenen Steam-Bibliothek. Das ZIP enthält weder Spieldateien noch Valve-DLLs. Der Launcher erklärt, wie ihr die passende Steamworks-DLL lokal bezieht oder auswählt. Windows-Vorschau 8 ist für Steam-Koop im Vordergrund gedacht, mit lokaler Admin-Schnittstelle. Keine Drittanbieter-WASM-Plugins, Linux-Hot-Updates oder direkten IP-Beitritte. Siehe [Windows-Kurzanleitung](packaging/windows/START-HERE.de.txt) und [Hinweise zum Paket](packaging/windows/README.md).

Am besten erst eine frische Testwelt ausprobieren, dann bei Bedarf eine Kopie importieren. [Linux-Vorschau 2](https://github.com/t8ls/pcds-enhanced/releases/tag/v0.9.0-preview.2) bleibt für **TPC 2.208 / Steam-Build 27285103** verfügbar.

Schreibt in [Testberichte und Fragen](https://github.com/t8ls/pcds-enhanced/issues/9), welche Plattform, Paketversion und welchen Steam-Build ihr nutzt und bei welchem Schritt es hakt. Joincodes und persönliche Pfade bitte aus Logs entfernen. Meldet euch auch gern, wenn alles klappt.

- [Release-Checkliste](packaging/beta/RELEASE-CHECKLIST.md)
- [Original-PCDS-Dokumentation](README.upstream.md) zur Architektur und als Referenz. Ihr Installer installiert das Originalprojekt, nicht diesen Fork.

## Häufige Fragen

**Müssen Mitspieler eine Mod installieren?**

Alle spielen mit dem unveränderten Steam-Client. Die Windows-Version nutzt Steam-Einladungen und unterstützt keinen direkten Beitritt per IP.

**Kann ich meinen Spielstand übernehmen?**

Sichere das Original. Importiere eine JSON-Kopie in einen separaten Datenordner. Ob du die Welt später wieder im Originalspiel nutzen kannst, ist nicht garantiert.

**Kann die Welt pausieren, wenn niemand spielt?**

Ja. Aktiviere im Windows-Launcher „Welt ohne Spieler pausieren“. Die Spielzeit steht dann still und der Server bleibt erreichbar.

<details>
<summary>Windows · Server-Optionen / Übersicht</summary>

Windows-Launcher mit Beispielpfaden. Zum Vergrößern das Bild öffnen.

![Server-Optionen](https://t8ls.github.io/pcds-enhanced/launcher-1.png)

![Übersicht](https://t8ls.github.io/pcds-enhanced/launcher-0.png)

</details>

## Danksagung und Lizenz

Das Fundament stammt von **perara und den PCDS-Mitwirkenden**. Danke an **Miju Games** für The Planet Crafter und an alle, die Koop-Probleme nachgestellt und Fixes ausprobiert haben. Das ist ein inoffizielles Community-Projekt ohne Verbindung zu Miju Games oder Valve.

Siehe [Lizenz mit Steamworks-Ausnahme](LICENSE) und [Hinweise zu Drittkomponenten](THIRD_PARTY_LICENSES).
