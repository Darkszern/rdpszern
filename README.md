# RDPSzern

Eine kleine Windows-App, mit der du deine **RDP-Verbindung schließen kannst, ohne
dass Roblox (oder eine andere App) stoppt**. Zusätzlich enthält sie einen
**Autoclicker** und einen **Macro-Recorder**, damit dein Account auch nach dem
Trennen der RDP-Session aktiv bleibt.

## Das Problem

Wenn du dich per RDP mit einem Windows-Rechner verbindest und das RDP-Fenster
schließt, **sperrt Windows die Session**. Eine gesperrte/getrennte Session
rendert den Desktop nicht mehr → Roblox friert ein oder schließt sich, und
Autoclicker/Macros funktionieren nicht mehr.

## Die Lösung – der `tscon`-Trick

`tscon <SessionID> /dest:console` leitet deine RDP-Session auf die **physische
Konsolen-Session** um. Dadurch:

- trennt sich die RDP-Verbindung,
- bleibt die Session aber **aktiv und entsperrt**,
- der Desktop rendert weiter → **Roblox läuft weiter**,
- Autoclicker & Macros laufen weiter.

Da `tscon` für die eigene Session **SYSTEM-Rechte** braucht, erledigt die App das
über eine kurzlebige geplante Aufgabe (Scheduled Task), die als `SYSTEM` läuft.

## Funktionen

| Tab          | Beschreibung |
|--------------|--------------|
| **RDP**      | „RDP trennen – Roblox weiterlaufen lassen" Button (tscon-Trick) |
| **Autoclicker** | Klicks/Sek. einstellbar, Links/Rechts, Hotkey **F6** zum Start/Stop |
| **Macros**   | Maus + Tastatur aufnehmen, abspielen (auch in Schleife), speichern/laden. Hotkey **F7** |

## Nutzung

1. Verbinde dich per RDP mit dem Rechner.
2. Starte Roblox und richte Autoclicker/Macro nach Bedarf ein.
3. Im Tab **RDP** auf **„RDP trennen"** klicken → RDP-Fenster schließen.
4. Roblox läuft weiter. Zum Weiterarbeiten verbindest du dich einfach erneut per RDP.

> **Wichtig:** Die App muss **als Administrator** laufen (das ist im Manifest
> hinterlegt, Windows fragt beim Start nach). Sie funktioniert nur auf dem
> Rechner, mit dem du per RDP verbunden bist – nicht auf deinem lokalen Client.

## Bauen

### Automatisch (GitHub Actions)

Bei jedem Push baut der Workflow `Build RDPSzern` eine fertige
`RDPSzern.exe` (siehe Actions → Artifacts → `RDPSzern-win-x64`).

### Lokal (auf Windows, .NET 8 SDK)

```powershell
dotnet publish src/RDPSzern/RDPSzern.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Die fertige Datei liegt danach unter `publish/RDPSzern.exe`.

## Hinweise / Disclaimer

- Der `tscon`-Trick ist eine reguläre Windows-Funktion; einige
  Umgebungen/Richtlinien können ihn einschränken.
- Nutze Autoclicker/Macros nur im Rahmen der jeweiligen Nutzungsbedingungen.
