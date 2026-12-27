# KOSMOS – Rezeptbuch und Produktionsplaner für SpaceGame

## Installation

Öffne **KOSMOS-1.1.0-x64.msi** per Doppelklick. Wähle im Installationsassistenten bei Bedarf zusätzlich die **Desktop-Verknüpfung** aus. Unter **Start → KOSMOS** findest du die Anwendung. Sie hat ein eigenes Symbol und funktioniert offline. Die Datei ist nicht digital signiert.

KOSMOS aktualisiert die Versionen 1.0.0 und 1.0.1. Der Einstellungsordner behält seinen bisherigen Namen, damit deine Favoriten erhalten bleiben. Der Installer richtet das Programm unter deinem Windows-Konto ein. Für einen anderen Nutzer muss die MSI in dessen Konto ausgeführt werden. Über **Einstellungen → Apps → Installierte Apps** kannst du das Programm wieder entfernen. Der Installationsassistent bietet bei erneutem Aufruf auch die Reparatur an. Vor einem Update das Programm schließen und die neuere MSI starten.

## Portable Ausgabe

Entpacke **KOSMOS-1.1.0-Portable.zip** vollständig in einen beschreibbaren Ordner und öffne **KOSMOS.exe**. Die Datei **portable.flag** muss daneben bleiben. Der Ordner **Daten** enthält deine Einstellungen, Favoriten und heruntergeladenen Kataloge. Nimm ihn beim Umzug mit. Schließe für ein Update das Programm und entpacke die neue ZIP in denselben Ordner. Behalte dabei **Daten**.

Beide Ausgaben sind für Windows x64, enthalten die .NET-Laufzeit und sind unsigniert. Du findest die Downloads und die SHA-256-Prüfsummen unter [GitHub Releases](https://github.com/skillmatic87/sg-kosmos/releases). Der [Produktionsplaner](https://skillmatic87.github.io/sg-kosmos/) funktioniert auch direkt im Browser.

## Rezepte finden

- **Strg+F** springt ins Suchfeld. Mit **Fracht II** findest du die Frachtraumerweiterung II. Drücke die Eingabetaste oder klicke einen Treffer an.
- Wähle bei mehreren Produkten das Zielprodukt. Die Stückzahl bezieht sich auf das Ergebnis. Der Rechner rundet auf volle Durchgänge auf.
- Ein Doppelklick auf eine Zutat übernimmt die erforderliche Menge. Bei mehreren Herstellungswegen kannst du zwischen ihnen wählen. **Alt+Links** und **Alt+Rechts** wechseln zwischen den Ansichten.
- Mit **Strg+D** setzt oder entfernst du einen Favoriten. **Originalbild anzeigen** öffnet die Rezeptaufnahme.

## Produktionsplan

Drücke **Strg+P** oder klicke auf **Produktionsplan**. Im Reiter **Herstellungswege** des Hauptfensters gilt der markierte Weg als Endrezept. Die Bevorzugung von Raffinerie oder Bordschmelze im Planfenster betrifft die Vorprodukte.

1. Wähle die Zielmenge und den bevorzugten Ort. Unter **Herstellungswege** im Planfenster kannst du einzelne Vorprodukte auf einen anderen Weg umstellen. Verfügbare Nebenprodukte werden zuerst verwendet. Der Plan sucht keine weltweit günstigste Kombination.
2. Links stehen alle Materialien, die du beschaffen musst. Dazu zählen auch Baupläne und Materialien ohne bekanntes Rezept. Bereits vorhandener Lagerbestand wird nicht abgezogen.
3. Doppelklicke auf einen Rohstoff und gib ganze Credits pro Stück ein. Verwende 0 für selbst beschaffte Materialien. Lass unbekannte Preise leer. Erst mit vollständigen Preisen erscheint der Gesamtbetrag.
4. Arbeite die Vorgangsliste von oben nach unten ab. Der markierte Schritt zeigt Einsatz und Ergebnis aller zugehörigen Läufe. Ein Doppelklick oder die Leertaste hakt ihn ab. Die Dauer ist die Summe der nacheinander ausgeführten Schritte.
5. Die **Materialbilanz** zeigt, was nach Abzug der Zielmenge übrig bleibt. **Plan kopieren** überträgt die Liste samt Preisen und Häkchen in die Zwischenablage.

Preise und Häkchen gelten für das jeweilige Planfenster. Eine Neuberechnung durch Änderung der Menge oder der Wege setzt die Häkchen zurück. Kopiere den Plan vor dem Schließen, wenn du ihn behalten möchtest.

## Rezeptordner und Updates

KOSMOS enthält 118 Rezeptvarianten und funktioniert offline. Unter **Datei** wählst du die Quelle.

- **Online-Katalog verwenden** lädt zuerst den lokalen Stand und sucht nach Aktualisierungen. KOSMOS prüft Größe, SHA-256, Struktur, Rezepte und Bilder eines neuen Katalogs vor der Übernahme. Bei Problemen bleibt der letzte lesbare Stand oder der mitgelieferte Katalog nutzbar.
- **Mitgelieferten Katalog verwenden** setzt die Anzeige auf die eingebauten Rezepte zurück.
- **Rezeptordner auswählen** öffnet einen eigenen Export mit Rezepte.json, Suchbildern und den zugehörigen Screenshots. Nach Änderungen aktualisiert **F5** die Ansicht. Der Python-Sammler bleibt eigenständig. Die installierte Ausgabe erkennt seinen Export unter Dokumente im Ordner **ChatGPT → Space-game** beim ersten Start. KOSMOS überschreibt diesen Ordner nicht.

Beim Start prüft KOSMOS höchstens einmal in 24 Stunden über GitHub Pages die Versionsdaten. Schalte dies bei Bedarf unter **Extras → Automatisch nach Updates suchen** ab. Bei gewähltem Online-Katalog werden passende neue Rezeptpakete automatisch von GitHub geladen. Für ein neues Programm öffnest du den Download selbst und entscheidest, wann du aktualisierst. **Hilfe → Nach Updates suchen** und **Hilfe → Rezeptdatenbank aktualisieren** funktionieren auch bei deaktivierter Automatik.

Bei der installierten Ausgabe liegen die persönlichen Daten unter **%LOCALAPPDATA%\SpaceGame-Rezeptbuch**. Sie bleiben bei der Deinstallation erhalten.

## Feedback

Über **Hilfe** kannst du einen Fehler melden oder eine Verbesserung vorschlagen. GitHub benötigt dafür ein Konto. Die Meldungen sind öffentlich. Entferne persönliche Daten vor dem Hochladen.
