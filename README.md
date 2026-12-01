# Plauschzeit

Zeitmessung fürs Plauschzeitfahren als Blazor-WebAssembly-PWA. Läuft im Browser, funktioniert offline und lässt sich auf dem Natel auf den Homescreen legen. Es gibt kein Backend: Alle Daten liegen im `localStorage` des Geräts.

## Ablauf am Rennabend

1. **Fahrer** einmalig importieren (CSV `Nr;Vorname;Nachname;Status`, z. B. Export der Homepage).
2. **Neues Rennen** erfassen: Datum, Strecke, Startart (Einzelstart mit 30/60/90/120 s Abstand, Massenstart oder Handicap), erste Startzeit, Startliste.
3. Mit **Rennen teilen** die Datei aufs Start- und aufs Ziel-Natel schicken und dort einlesen.
4. **Start-Natel:** zeigt die Uhr, einen Countdown mit Piepton und den nächsten Fahrer. Verschobene oder ausgefallene Starts werden hier erfasst und mit «Korrekturen teilen» ans Ziel geschickt.
5. **Ziel-Natel:** Alle Fahrer, die unterwegs sind, erscheinen als Nummern-Knöpfe. Kommt einer ins Ziel, tippt man auf seine Nummer. Wenn mehrere gleichzeitig kommen, nimmt man mit «ZIEL» nur die Zeit und ordnet die Nummer danach zu.
6. **Resultate:** Die Rangliste entsteht sofort. Export als CSV oder als Text zum Teilen.

Die Startzeiten werden aus der Startliste berechnet. Deshalb reicht ein Natel im Ziel, solange nach Plan gestartet wird. Die Uhrzeit kommt von der Systemuhr des Natels, die über das Netz synchronisiert wird. Die Fahrzeit wird auf ganze Sekunden abgerundet. Bei Handicap wird nach Zieleinlauf rangiert.

## Entwicklung

```bash
dotnet run --project src/Plauschzeit
dotnet test tests/Plauschzeit.Tests
```

## Deployment

Jeder Push auf `main` baut die App mit GitHub Actions, führt die Tests aus und veröffentlicht sie auf GitHub Pages. Einmalig in den Repo-Einstellungen unter **Settings → Pages → Source** «GitHub Actions» wählen. Die App ist danach unter `https://<user>.github.io/<repo>/` erreichbar.

## Ideen für später

- Sync zwischen Start und Ziel über ein kleines Backend (z. B. Azure Functions)
- Direkter Upload der Resultate auf die Homepage
- Automatische Berechnung der Handicap-Abstände
- RFID-Leser als zusätzlicher Messpunkt
