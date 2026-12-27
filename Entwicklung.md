# Entwicklung und Paketbau

Die Lösung nutzt .NET 10 für Windows x64. Öffne KOSMOS.sln in Visual Studio 2026 mit installiertem .NET-10-SDK und der Workload „.NET-Desktopentwicklung“. Wähle WinForms als Startprojekt. Alternativ funktionieren die folgenden Befehle in PowerShell 7 mit dem lokal entpackten SDK im Projekt unter .tools\dotnet oder mit einem regulär installierten .NET-10-SDK.

## Kompilieren und testen

```powershell
. .\Umgebung.ps1
dotnet build KOSMOS.sln -m:1
dotnet Tests/bin/Debug/net10.0-windows/win-x64/Tests.dll
```

Die mitgelieferten Referenzdaten in Tests/Vergleich.json gelten für die geprüften 118 Varianten. Tests/referenz.py erzeugt sie aus der ursprünglichen Python-Anwendung im übergeordneten Ordner. Nur diese Neuerzeugung benötigt Python. Mit dem zusätzlichen Argument --fenster werden die Windows-Forms-Tests samt Vorschaubildern ausgeführt. Sie benötigen ein interaktives Windows und den Sammlerexport im übergeordneten Ordner. Sie verändern keine Rezepte.

Core enthält den parserbasierten Katalog und die Berechnung mit BigInteger. WinForms lädt den mitgelieferten Bestand aus der eingebetteten Ressource Katalog.zip und bevorzugt einen ausgewählten externen Export. Die relativen Bildpfade sind stabile Schlüssel für Favoriten und die Routenwahl. Nach Änderungen des Ausgangskatalogs erzeugt .\Katalog.ps1 den eingebetteten Stand aus den geprüften Katalogeinträgen und aktualisiert das Programmsymbol. Nur der Sammler schreibt den externen Export.

## Windows Installer

Erstellen.ps1 erstellt die eigenständige EXE und baut das separate WiX-Projekt. Dafür ist keine Visual-Studio-Erweiterung erforderlich. Beim erstmaligen Paketabruf ist Internetzugriff nötig. Vor dem Build die [WiX-Bedingungen](https://docs.firegiant.com/wix/osmf/) prüfen und nur bei Zustimmung den Schalter verwenden.

```powershell
.\Erstellen.ps1 -WiXLizenzAkzeptiert -Version 1.0.1
```

Das Skript schreibt die MSI in Release. Für Updates Versionsnummer erhöhen und den UpgradeCode sowie die Feature-IDs beibehalten. Die Schnittstelle zum Sammler bleibt unverändert. Bei einem neuen .NET-Sicherheitsupdate das SDK erneuern und ein neues Paket mit aktueller Laufzeit ausliefern.

Tests/Installation.ps1 ist für ein Testkonto ohne bestehende Installation und ohne gespeicherte Einstellungen vorgesehen. Es installiert und entfernt die eigenen Testpakete tatsächlich, verschiebt bei der Reparaturprüfung die verifizierte Test-EXE in den Testordner und belässt die angelegten Benutzereinstellungen. Vorher das veröffentlichte Vorgängerpaket SpaceGame-Rezeptbuch-1.0.0-x64.msi in Release ablegen. Dann Version 1.0.1 bauen und das Testskript ausführen. Für einen erneuten Test einen frischen Testordner und ein frisches Benutzerprofil verwenden.
