# KOSMOS – Rezeptbuch und Produktionsplaner für SpaceGame

## Installation

Öffne **KOSMOS-1.0.1-x64.msi** per Doppelklick. Wähle im Installationsassistenten bei Bedarf zusätzlich die **Desktop-Verknüpfung** aus. Unter **Start → KOSMOS** findest du die Anwendung. Sie hat ein eigenes Symbol und funktioniert offline. Die Datei ist nicht digital signiert.

KOSMOS aktualisiert das bisherige SpaceGame Rezeptbuch 1.0.0. Der Einstellungsordner behält seinen bisherigen Namen, damit deine Favoriten erhalten bleiben. Der Installer richtet das Programm unter deinem Windows-Konto ein. Für einen anderen Nutzer muss die MSI in dessen Konto ausgeführt werden. Über **Einstellungen → Apps → Installierte Apps** kannst du das Programm wieder entfernen. Der Installationsassistent bietet bei erneutem Aufruf auch die Reparatur an. Vor einem Update das Programm schließen und die neuere MSI starten.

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

Beim ersten Start wird unter Dokumente im Ordner **ChatGPT → Space-game** nach dem Sammlerexport gesucht. Der Python-Sammler bleibt eigenständig. Nach dem Prüfen und Exportieren neuer Rezepte genügt **F5**. Unter **Datei → Rezeptordner auswählen** kannst du einen anderen Ordner mit Rezepte.json, Suchbildern und den zugehörigen Screenshots einstellen.

**Datei → Mitgelieferten Katalog verwenden** schaltet auf die eingebauten 118 Varianten zurück. Kann ein externer Ordner beim Start nicht geladen werden, greift das Programm auf den mitgelieferten Stand zurück. Bei einem Fehler während der Aktualisierung bleibt der geöffnete Katalog erhalten.

Favoriten, Fenstergröße und Ordnerauswahl findest du in **%LOCALAPPDATA%\SpaceGame-Rezeptbuch\Einstellungen.json**. Diese Datei und die Daten des Sammlers bleiben beim Deinstallieren erhalten.
