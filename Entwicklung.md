# Entwicklung und Paketbau

Die Lösung nutzt .NET 10 für Windows x64. Öffne KOSMOS.sln in Visual Studio 2026 mit installiertem .NET-10-SDK und der Workload „.NET-Desktopentwicklung“. Wähle WinForms als Startprojekt. Alternativ funktionieren die folgenden Befehle in PowerShell 7 mit dem lokal entpackten SDK im Projekt unter .tools\dotnet oder mit einem regulär installierten .NET-10-SDK.

## Kompilieren und testen

```powershell
. .\Umgebung.ps1
dotnet build KOSMOS.sln -m:1
dotnet Tests/bin/Debug/net10.0-windows/win-x64/Tests.dll
```

Die mitgelieferten Referenzdaten in Tests/Vergleich.json gelten für die geprüften 118 Varianten. Tests/referenz.py erzeugt sie aus der ursprünglichen Python-Anwendung im übergeordneten Ordner. Nur diese Neuerzeugung benötigt Python. Mit dem zusätzlichen Argument --fenster werden die Windows-Forms-Tests samt Vorschaubildern ausgeführt. Sie benötigen ein interaktives Windows und prüfen bei vorhandenem Sammlerexport auch diesen. Sie verändern keine Rezepte.

Core enthält den parserbasierten Katalog und die Berechnung mit BigInteger. WinForms lädt den mitgelieferten Bestand aus der eingebetteten Ressource Katalog.zip und bevorzugt einen ausgewählten externen Export. Die relativen Bildpfade sind stabile Schlüssel für Favoriten und die Routenwahl. Nach Änderungen des Ausgangskatalogs erzeugt .\Katalog.ps1 den eingebetteten Stand aus den geprüften Katalogeinträgen und aktualisiert das Programmsymbol. Nur der Sammler schreibt den externen Export.

## Windows Installer

Erstellen.ps1 erstellt die eigenständige EXE und baut das separate WiX-Projekt. Dafür ist keine Visual-Studio-Erweiterung erforderlich. Beim erstmaligen Paketabruf ist Internetzugriff nötig. Vor dem Build die [WiX-Bedingungen](https://docs.firegiant.com/wix/osmf/) prüfen und nur bei Zustimmung den Schalter verwenden.

```powershell
.\Erstellen.ps1 -WiXLizenzAkzeptiert -Version 1.1.0 -KatalogVersion 1.0.0
```

Die Ausgabe in Release enthält MSI, portable ZIP, Rezeptarchiv und SHA256.txt. Paketdaten.ps1 erstellt dazu docs/version.json. Bei Programmupdates die Versionsnummer in Directory.Build.props, Erstellen.ps1, Installer/Installer.wixproj und der Dokumentation erhöhen. UpgradeCode und Feature-IDs beibehalten. Aktualisierung.Basis benennt die Version des eingebetteten Katalogs. Zum Aktualisieren der mitgelieferten Laufzeit mit einem aktuellen .NET-SDK neu bauen.

## Freigabe prüfen

```powershell
.\Freigabe.ps1 -Tag v1.1.0
.\Tests\Portable.ps1
.\Tests\Installation.ps1
```

Der erste Befehl überprüft Dateien, Links, Prüfsummen und den vollständigen Katalog lokal. Der portable Test startet die entpackte Anwendung zweimal in einem eigenen Profil. Der MSI-Test ist für ein Testkonto ohne Installation und ein unbenutztes Tests/bin/KOSMOS-Installer-1.1.0 vorgesehen. Er installiert tatsächlich die veröffentlichte KOSMOS-1.0.1-x64.msi aus Release, aktualisiert auf 1.1.0, verschiebt für den Reparaturtest die geprüfte Test-EXE in den Testordner und prüft die Deinstallation sowie die Standardinstallation. Die gespeicherten Einstellungen dürfen sich nicht ändern.

## Browserplaner

GitHub Pages stellt den Planer aus main im Ordner /docs bereit. Webkatalog.ps1 übernimmt Rezeptdaten und Symbole aus dem geprüften WinForms/Katalog.zip. Browserplaner.ps1 bündelt alles in Release/KOSMOS-Planer.html zum direkten Öffnen ohne Internet. Paketdaten.ps1 ruft beide Skripte beim Paketbau auf.

Die Berechnung in docs/plan.js folgt Core/Plan.cs. Nach Änderungen an Rechenregeln oder Rezepten mit Tests/Webplan.cjs gegen die gemeinsame Referenz prüfen. Tests/Web.cjs nutzt Chrome unter Windows. Über CHROME lässt sich der Browserpfad ändern.

```powershell
.\Webkatalog.ps1
.\Browserplaner.ps1
node Tests/Webplan.cjs
npm.cmd install --prefix .tools/webtest playwright-core --no-audit --no-fund --ignore-scripts
$env:NODE_PATH="$PWD/.tools/webtest/node_modules"
node Tests/Web.cjs
node Tests/Web.cjs ([uri](Get-Item -LiteralPath 'Release/KOSMOS-Planer.html').FullName).AbsoluteUri
```

## Veröffentlichen

Versionen, Links, Änderungsverlauf und Screenshots in docs vor dem Commit prüfen. Nach erfolgreicher Prüfung den Stand auf main pushen. Die Freigabe verwendet die für github.com eingerichtete Git-Anmeldung des Projektinhabers. Sie akzeptiert nur den mit main übereinstimmenden sauberen Arbeitsstand, prüft die hochgeladenen Dateien im Entwurf und veröffentlicht erst danach. Vorhandene öffentliche Releases bleiben unverändert.

```powershell
.\Freigabe.ps1 -Tag v1.1.0 -Freigeben
dotnet Tests/bin/Release/net10.0-windows/win-x64/Tests.dll --online
node Tests/Web.cjs https://skillmatic87.github.io/sg-kosmos/
```

Die Online-Prüfung benötigt das abgeschlossene Pages-Deployment. Die Prüfsummen stammen aus demselben GitHub-Projekt wie die Dateien. Sie helfen, beschädigte Downloads zu erkennen. Die Pakete besitzen keine Herausgebersignatur.

## Eigenständige Rezeptupdates

Nach fachlicher Prüfung der Änderungen am Sammlerexport mit Katalog.ps1 das Archiv erneuern. Die nächste Katalogversion muss höher sein. Bei geänderten Berechnungen auch die Referenzfälle prüfen. Die letzte Programmversion und deren Downloads bleiben im Manifest erhalten. Für einen reinen Katalog-Release werden nur die Rezept-ZIP und SHA256.txt bereitgestellt.

```powershell
.\Katalog.ps1
.\Paketdaten.ps1 -KatalogVersion 1.0.1 -Minimum 1.1.0
.\Freigabe.ps1 -Tag katalog-1.0.1
# Nach den Tests und dem Push auf main
.\Freigabe.ps1 -Tag katalog-1.0.1 -Freigeben
```

Für eine Korrektur immer eine höhere Version veröffentlichen. Bei Bedarf den letzten intakten Bestand unter neuer Versionsnummer paketieren. Nutzer können unter Datei jederzeit den mitgelieferten Katalog wählen. Der externe Sammlerordner bleibt unangetastet.
