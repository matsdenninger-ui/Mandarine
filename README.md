# Zytrus 🍋 – Zero-Click-Dateiwerkzeug für E-Mail-Anhänge (Windows)

Läuft unsichtbar im Infobereich. Ziehst du Dateien mit gedrückter **Umschalttaste (⇧)**, springt eine **Zitronenscheibe** unter dem Mauszeiger auf: hellgelber Rand mit Stängel, jede Funktion ein durchsichtiges Glas-Stück. Datei auf ein Stück ziehen – fertig. Alles passiert lokal auf dem PC, ohne Cloud.

Der Glas-Effekt ist eine Portierung des Shaders aus [liquid-glass-js](https://github.com/matsdenninger-ui/liquid-glass-js): Lichtbrechung am Rand jedes Stücks, Milchglas-Unschärfe und Tönung in Fruchtfarbe – berechnet aus einem Schnappschuss des Bildschirms hinter der Zitrone.

## Bedienung

| Aktion | Ergebnis |
|---|---|
| Dateien/Ordner mit **⇧** ziehen | Die **Zitrone** springt unter dem Mauszeiger auf. Jedes Stück ist eine Funktion – Datei auf ein Stück ziehen und loslassen. Die Mitte erklärt das Stück unter dem Cursor; in der Mitte loslassen = abbrechen. Stücke, die nicht zu den Dateien passen, sind ausgegraut. |
| Rechtsklick → **Senden an → Zytrus – Optionen** | Dieselbe Zitrone zum Anklicken (Tasten **1–9**, **Esc** schließt). |
| Rechtsklick → **Senden an → Zytrus – Für E-Mail komprimieren** | Direkt komprimieren, ohne Auswahl. |
| Klick aufs Tray-Symbol | **Einstellungen** mit Live-Vorschau. Rechtsklick: Schnellmenü. |

Stücke ab Werk (im Uhrzeigersinn ab oben): E-Mail · Extra klein · JPEG · PNG · Bilder → PDF · Metadaten · Sensibles schwärzen · Alles schwärzen · ZIP.

Nach jeder Aktion: dezenter Systemton, Toast unten rechts, **Ergebnis in der Zwischenablage** (Strg+V fügt es in Outlook als Anhang ein) und **im Explorer markiert**. Originale werden nie verändert; Ergebnisse landen als `Name_email.jpg` daneben (oder in `Downloads\Zytrus`, wenn der Ordner nicht beschreibbar ist).

## Was beim Komprimieren passiert

„Für E-Mail“ macht **jede Datei kleiner, wenn das ohne sichtbaren Verlust deutlich spart** – nicht erst, wenn das Limit überschritten ist – und sorgt dafür, dass alles zusammen unter das Limit passt. Bringt Verkleinern weniger als 10 %, bleibt das Original („Schon optimal“).

1. **Verlustfreier Durchgang:** EXIF/GPS, XMP, IPTC und Kommentare werden aus JPEG/PNG entfernt, ohne die Bilddaten anzufassen (Ausrichtung bleibt erhalten). HEIC/WebP/AVIF/TIFF/BMP werden in JPEG (oder PNG bei Transparenz) umgewandelt.
2. **Erste Stufe – immer:**
   - Bilder: Farbprofil → sRGB, lange Kante höchstens 3200 px, JPEG-Qualität 85. Screenshots bleiben PNG, solange JPEG nicht viel kleiner wäre.
   - PDFs: eingebettete Fotos mit 200 dpi neu kodiert (Text bleibt markierbar).
   - Word/PowerPoint/Excel: Bilder in `*/media/` auf 2048 px, Dateinamen bleiben gleich.
3. **Weitere Stufen – nur solange alles zusammen noch über dem Limit liegt:** Bilder bis 800 px / Qualität 56, PDFs bis 96 dpi und zuletzt als Bild-PDF, Office-Bilder bis 800 px.
4. **Videos** werden auf höchstens 6 Mbit/s gedeckelt (Full HD sieht in der Mail damit gleich aus) und bekommen das verbleibende Budget, nach Laufzeit aufgeteilt. Umgewandelt wird mit dem Windows-eigenen Media-Foundation-Encoder in H.264/AAC-MP4; 60-fps-Clips werden auf 30 fps halbiert, die Auflösung folgt der Bitrate (1080p → 360p), Hochkant-Videos bleiben hochkant.
5. **Große Tabellen, Texte, Logs** werden gezippt, wenn das spürbar hilft. **Ordner, ZIPs und mehr als 10 Dateien** werden zu einem ZIP gebündelt; enthaltene ZIPs werden ausgepackt, ihr Inhalt mitkomprimiert und wieder gepackt.

**„Extra klein“** geht von Anfang an kräftiger ran: Fotos höchstens 1600 px, PDFs ~120 dpi, Office-Bilder 1280 px, Videos höchstens 2 Mbit/s – und alles zusammen unter 6 MB.

Warum 17 MB statt 25 MB? Mails werden Base64-kodiert verschickt (+ ~37 %). 17 MB Dateien ergeben ≈ 24 MB auf dem Server – das passt bei Gmail, Outlook.com und iCloud. Für Firmen-Exchange (oft 10 MB) gibt es im Tray-Menü die Stufe „≤ 6 MB“.

## Berechtigungen (Unterschied zu macOS)

Windows braucht **keine** Freigabe wie „Bedienungshilfen“ oder „Eingabeüberwachung“:

- **Globale ⇧-Erkennung:** Low-Level-Maus-Hook (`SetWindowsHookEx(WH_MOUSE_LL)`) plus `GetAsyncKeyState` – läuft als normaler Benutzer. Einschränkung: Ziehvorgänge aus Fenstern, die *als Administrator* laufen, sieht ein normaler Prozess nicht (UIPI).
- **Drag & Drop, Zwischenablage, Explorer-Markierung:** Standard-Shell-APIs (`CF_HDROP`, `SHOpenFolderAndSelectItems`).
- **Autostart / „Senden an“:** nur im Benutzerprofil (`HKCU\…\Run`, `%APPDATA%\Microsoft\Windows\SendTo`).
- **SmartScreen:** Eine selbst gebaute, unsignierte `.exe` löst beim ersten Start „Der Computer wurde durch Windows geschützt“ aus → *Weitere Informationen → Trotzdem ausführen*. Für die Weitergabe an andere: Code-Signing-Zertifikat verwenden.

Optionale Windows-Komponenten (kostenlos, meist schon vorhanden):
- **HEIF-Bilderweiterungen** (Microsoft Store) für iPhone-Fotos (.heic).
- **HEVC-Videoerweiterungen** zum *Lesen* von iPhone-Videos (HEVC). Ausgegeben wird immer H.264, das jeder Empfänger abspielen kann.
- **Sprachpaket mit Texterkennung (OCR)** für die Schwärzen-Funktion – bei deutschem Windows normalerweise installiert.

## Bauen

Voraussetzung: Windows 10 (1809+) oder 11, [.NET 10 SDK](https://dotnet.microsoft.com/download) (`winget install Microsoft.DotNet.SDK.10`).

```powershell
.\build.ps1              # → publish\win-x64\Zytrus.exe (eigenständig, kein .NET auf dem Ziel-PC nötig)
.\build.ps1 win-arm64    # für ARM-Geräte
```

Oder ohne lokale Installation: Ordner in ein GitHub-Repository hochladen – der Workflow in `.github/workflows/build.yml` baut die `.exe` für x64 und ARM64 automatisch (Reiter *Actions* → *Artifacts*).

Zum Entwickeln: `src/Zytrus/Zytrus.csproj` in Visual Studio 2022/2026 oder VS Code (C# Dev Kit) öffnen und F5.

## Projektstruktur

```
src/Zytrus/
├─ App.xaml(.cs)              Hintergrund-Agent: verdrahtet Tray, Hook, Zitrone, Einstellungen, Jobs
├─ Settings.cs                %APPDATA%\Zytrus\settings.json
├─ SingleInstance.cs          eine Instanz pro Benutzer, Named Pipe für „Senden an“-Aufrufe
├─ Native/
│  ├─ GlobalDragWatcher.cs    WH_MOUSE_LL-Hook: Maustaste + Bewegung + Auslösetaste → Zitrone zeigen
│  ├─ WindowEffects.cs        Acrylic (Windows 11), DPI-genaue Platzierung und Bildschirmbereich
│  ├─ ShellIntegration.cs     Senden an, Autostart, Explorer-Markierung, Zwischenablage
│  └─ Win32.cs                P/Invoke
├─ Core/
│  ├─ EmailPipeline.cs        Budget-Logik: verlustfrei → Qualitätsleiter → Videobudget
│  ├─ ActionRunner.cs         Menü-Aktionen (Konvertieren, Metadaten, Schwärzen, ZIP)
│  ├─ InputExpander.cs        Ordner/ZIPs → Dateiliste mit relativen Pfaden
│  ├─ OutputPlanner.cs        Zielordner, Dateinamen, ZIP-Bündelung
│  ├─ ActionCatalog.cs        Symbol, Kurzname und Beschreibung jeder Funktion
│  └─ Models.cs               Datentypen, Dateiarten, Größenformat
├─ Processing/
│  ├─ ImageCodec.cs           WIC/WPF: Dekodieren, sRGB, EXIF-Drehung, Skalieren, JPEG/PNG
│  ├─ MetadataStripper.cs     verlustfreies Entfernen von EXIF/XMP/IPTC (JPEG, PNG)
│  ├─ ImageCompressor.cs      Bild-Leiter
│  ├─ VideoCompressor.cs      MediaTranscoder (H.264/HEVC), Bitrate aus Zielgröße
│  ├─ PdfCompressor.cs        PDFsharp: Bilder in PDFs neu kodieren; Metadaten
│  ├─ PdfRasterizer.cs        Windows.Data.Pdf: Seiten rendern (Bild-PDF, Seiten → JPEG)
│  ├─ MiniPdfWriter.cs        schreibt Bild-PDFs
│  ├─ OfficeCompressor.cs     Bilder in .docx/.pptx/.xlsx
│  ├─ Redactor.cs             Windows-OCR + Muster (E-Mail, IBAN, Telefon, Karten) → schwarze Balken
│  └─ ZipBuilder.cs           ZIP, bereits komprimierte Medien werden nur gespeichert
└─ UI/
   ├─ CitrusView.cs           zeichnet die Scheibe: hellgelber Rand, Stängel, Glas-Stücke, Glas-Mitte; Hover-Animation
   ├─ LiquidGlass.cs          Port des liquid-glass-js-Shaders: Bildschirm-Schnappschuss → Brechung, Unschärfe, Tönung
   ├─ CitrusWindow.xaml       Zitrone zum Draufziehen (und zum Anklicken bei „Senden an“)
   ├─ SettingsWindow.xaml     Einstellungen im Windows-11-Stil mit Live-Vorschau
   ├─ ToastWindow.xaml        Fortschritt/Ergebnis
   ├─ TrayIcon.cs             Infobereich-Symbol und Schnellmenü
   ├─ JobRunner.cs            Warteschlange, Zwischenablage, Explorer, Ton
   └─ Theme.xaml / Theme.cs   Hell/Dunkel nach Windows-Einstellung
tests/Zytrus.SelfTest/        Selbsttest auf Windows (siehe unten), wird nicht ausgeliefert
```

Einzige externe Abhängigkeit: [PDFsharp](https://github.com/empira/PDFsharp) (MIT). Bild, Video, PDF-Rendering und OCR kommen aus Windows selbst. Lizenzhinweise: `THIRD-PARTY-NOTICES.txt`.

## Einstellungen

Klick aufs Zitronen-Symbol unten rechts öffnet das Einstellungsfenster. Links siehst du deine Zitrone live vor einem Beispiel-Hintergrund (damit der Glas-Effekt sichtbar ist), rechts die Optionen. Alles gilt sofort.

- **Stücke:** jede Funktion an- oder abwählen und mit den Pfeilen sortieren (mindestens zwei).
- **Aussehen:** Sorte (Zitrone, Limette, Orange, Grapefruit), Glas-Unschärfe, Lichtbrechung am Rand, Tönung, Größe, Position, Beschriftung.
- **Auslösen:** an/aus, Taste beim Ziehen (⇧, Strg oder ⇧+Strg), nur Explorer/Browser/Mail oder alle Programme.
- **Komprimierung:** Limit für „E-Mail“ (17 MB) und „Extra klein“ (6 MB), Metadaten entfernen, Videos als HEVC.
- **Ergebnis:** neben dem Original oder fester Ordner, Namenszusatz, ab wie vielen Dateien gezippt wird, Zwischenablage, Explorer, Ton.
- **System:** mit Windows starten, „Senden an“-Einträge.

Gespeichert wird in `%APPDATA%\Zytrus\settings.json`. Beim ersten Start entfernt Zytrus die „Senden an“-Einträge und den Autostart der alten „Mandarine“-Version.

Protokoll: `%LOCALAPPDATA%\Zytrus\log.txt`.

## Weitergeben

Zytrus darf kostenlos oder kommerziell weitergegeben werden. Bedingung der eingebauten Open-Source-Bausteine (MIT-Lizenz): **`THIRD-PARTY-NOTICES.txt` gehört immer mit dazu** – am einfachsten `Zytrus.exe` und diese Datei zusammen in ein ZIP packen. Der GitHub-Build legt beide Dateien automatisch zusammen ab.

PDFsharp ist bewusst auf Version 6.2.4 festgelegt: Ab 6.5 gilt AGPL oder eine kommerzielle Lizenz.

## Grenzen

- Anhänge, die man direkt **aus Outlook** oder Bilder aus dem Browser zieht, sind virtuelle Dateien – Zytrus speichert sie kurz im Temp-Ordner zwischen; das Ergebnis landet dann in `Downloads\Zytrus`.
- .7z/.rar werden unverändert übernommen (nur ZIP wird neu gepackt).
- Schwärzen basiert auf Texterkennung: Ergebnis vor dem Versand kurz ansehen. Geschwärzte PDFs sind Bild-PDFs, damit unter den Balken wirklich nichts mehr steht.
- Ein Video, das selbst bei ~220 kbit/s nicht ins Limit passt, wird nicht verunstaltet – Zytrus meldet das und empfiehlt einen Freigabe-Link.

## Selbsttest

Bei jedem Push auf `zytrus` führt GitHub Actions zusätzlich `tests/Zytrus.SelfTest` auf einem echten Windows aus: Er erzeugt Testdateien (Handyfoto mit GPS, 12 Fotos, Scan-PDF, PDF mit Text, Word-Datei, CSV, Ordner, ZIP, drei Videos), schickt jede Funktion darüber und prüft das Ergebnis (Größe, Seitenzahl, Drehung, Ton, Metadaten weg, Schwärzungen gefunden …). Außerdem zeichnet er die Zitrone. Bericht und Bilder liegen danach auf dem Branch **`zytrus-test`** (`bericht.md`, `bilder/`).

Lokal: `dotnet run --project tests/Zytrus.SelfTest -- bericht videos arbeit` (der Arbeitsordner darf nicht im Temp-Ordner liegen).

Was der Selbsttest nicht abdeckt und einmal von Hand geprüft werden sollte:

1. Im Explorer 3 Fotos markieren, ziehen, ⇧ drücken → Zitrone unter dem Cursor; auf „E-Mail“ loslassen → Toast, Strg+V in Outlook fügt sie ein.
2. iPhone-Foto (.heic) und iPhone-Video (HEVC) – brauchen die HEIF-/HEVC-Erweiterungen aus dem Microsoft Store.
3. Word/PowerPoint → PDF/JPEG mit installiertem Office.
4. Rechtsklick → Senden an → *Zytrus – Optionen*.
