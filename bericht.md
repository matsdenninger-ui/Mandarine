# Zytrus – Selbsttest auf Windows

Commit `932f2950d01eebd97ebfbbe4092043e9c6e8f2a7` · 2026-12-09 11:07 UTC

**36 OK · 1 Hinweise · 8 Fehler · 0 übersprungen**

## Umgebung
- Windows: Microsoft Windows 10.0.26100 (X64)
- .NET: .NET 10.0.16
- Texterkennung (OCR): en-US
- Microsoft Office: nicht installiert
- Testdateien: IMG_4711.jpg 4,4 MB, 12 Fotos zusammen 52,4 MB, Scan_6_Seiten.pdf 18,9 MB, Rechnung.pdf 4,5 MB, Bericht.docx 8,7 MB, scan.tif 12,4 MB, Export.csv 25,0 MB, Videos: clip_hochkant.mov 43,5 MB, clip_kurz.mp4 9,8 MB, clip_60fps.mp4 9,7 MB

## Ergebnisse

| Bereich | Test | Ergebnis | Dauer | Details |
|---|---|---|---|---|
| E-Mail (17 MB) | Handyfoto 12 MP mit GPS, hochkant | FEHLER | 0.2 s | Foto wurde nicht spürbar kleiner (Komprimierung greift erst über dem Limit) · „1 Datei bereit“ 4,4 MB → 4,4 MB · 4,4 MB → 4,4 MB |
| E-Mail (17 MB) | 12 Fotos (~55 MB) → ZIP unter 17 MB | OK | 1.9 s | „ZIP bereit · 12 Dateien“ 52,4 MB → 11,1 MB · 52,4 MB → 11,1 MB |
| E-Mail (17 MB) | Ordner „Urlaub“ (Fotos, Word, Text) | OK | 0.7 s | „ZIP bereit · 6 Dateien“ 26,2 MB → 4,2 MB · Urlaub/Notizen.txt, Urlaub/Reiseplan.docx, Urlaub/Strand_1.jpg, Urlaub/Strand_2.jpg, Urlaub/Tag 2/Strand_3.jpg, Urlaub/Tag 2/Strand_4.jpg |
| E-Mail (17 MB) | ZIP-Datei mit Fotos | OK | 0.9 s | „ZIP bereit · 6 Dateien“ 26,2 MB → 4,2 MB |
| E-Mail (17 MB) | Scan-PDF 6 Seiten | OK | 1.0 s | „1 Datei bereit“ 18,9 MB → 2,1 MB · 18,9 MB → 2,1 MB |
| E-Mail (17 MB) | PDF mit Text und Bild | FEHLER | 0.0 s | PDF wurde nicht spürbar kleiner · „Passt bereits“ 4,5 MB – Original wird verwendet · 4,5 MB → 4,5 MB |
| E-Mail (17 MB) | Word-Datei mit 2 Fotos | FEHLER | 0.0 s | Word-Datei wurde nicht spürbar kleiner · „Passt bereits“ 8,7 MB – Original wird verwendet · 8,7 MB → 8,7 MB |
| E-Mail (17 MB) | Kleines Bild (100 KB) | OK | 0.0 s | „Passt bereits“ 63 KB – Original wird verwendet |
| E-Mail (17 MB) | PNG-Bildschirmfoto | OK | 0.0 s | „1 Datei bereit“ 165 KB → 165 KB · Bildschirmfoto_email.png: 165 KB → 165 KB |
| E-Mail (17 MB) | PNG mit Transparenz | OK | 0.0 s | „Passt bereits“ 293 KB – Original wird verwendet |
| E-Mail (17 MB) | TIFF und BMP → JPEG | OK | 0.1 s | „2 Dateien bereit“ 15,5 MB → 1,3 MB |
| E-Mail (17 MB) | Große CSV-Tabelle (25 MB) | FEHLER | 0.0 s | Tabelle bleibt über 17 MB (wird nicht gepackt) · „Passt bereits“ 25,0 MB – Original wird verwendet · Warnungen: Ziel von 17 MB nicht ganz erreicht – nicht komprimierbare Dateien sind zu groß. / Größer als 17 MB – evtl. lehnt der Mailserver ab. · Export.csv 25,0 MB |
| E-Mail (17 MB) | Video 30 s Full HD, hochkant (MOV) | OK | 10.1 s | „1 Datei bereit“ 43,5 MB → 15,1 MB · 43,5 MB → 15,1 MB, 1280×720, Drehung 270° (Quelle 270°), 30 fps, Ton: ja |
| E-Mail (17 MB) | Kurzes Video mit hoher Bitrate (passt schon) | FEHLER | 0.0 s | Video wurde nicht spürbar kleiner · „Passt bereits“ 9,8 MB – Original wird verwendet · 9,8 MB → 9,8 MB |
| E-Mail (17 MB) | Video 60 fps ohne Ton, Ziel 3 MB | OK | 2.4 s | „1 Datei bereit“ 9,7 MB → 2,9 MB · 9,7 MB → 2,9 MB, 30 fps |
| E-Mail (17 MB) | Video 30 s mit Ton, knappes Ziel 2 MB | OK | 5.5 s | „1 Datei bereit“ 43,5 MB → 1,9 MB · 1,9 MB, 640×360 |
| E-Mail (17 MB) | Gemischt: Foto, PDF, Word, Video | OK | 10.4 s | „4 Dateien bereit“ 75,5 MB → 16,2 MB · 75,5 MB → 16,2 MB in 4 Datei(en) |
| Extra klein (6 MB) | Handyfoto 12 MP | FEHLER | 0.1 s | „Extra klein“ verkleinert das Foto nicht · „1 Datei bereit“ 4,4 MB → 4,4 MB · 4,4 MB → 4,4 MB, 3024×4032 |
| Extra klein (6 MB) | 12 Fotos | OK | 2.3 s | „ZIP bereit · 12 Dateien“ 52,4 MB → 4,9 MB |
| Extra klein (6 MB) | Scan-PDF 6 Seiten | OK | 0.7 s | „1 Datei bereit“ 18,9 MB → 2,1 MB · 18,9 MB → 2,1 MB |
| Extra klein (6 MB) | Video 30 s Full HD | OK | 8.0 s | „1 Datei bereit“ 43,5 MB → 5,6 MB · 5,6 MB, 960×540 |
| In JPEG umwandeln | PNG mit Transparenz | OK | 0.1 s | „In JPEG umgewandelt“ 1 Datei · 109 KB |
| In JPEG umwandeln | TIFF | OK | 0.1 s | 12,4 MB → 1,2 MB |
| In JPEG umwandeln | PDF → ein Bild pro Seite | OK | 0.5 s | „In JPEG umgewandelt“ 2 Dateien · 184 KB |
| In JPEG umwandeln | Word-Datei (ohne Office) | HINWEIS | 0.2 s | „In JPEG umgewandelt“ 1 Datei · 67 KB · Warnungen: Bericht.docx: Microsoft Office nicht gefunden – nur Vorschaubild. · ⚠ Ohne Office nur Vorschaubild |
| In JPEG umwandeln | Video → Vorschaubild | OK | 0.2 s | „In JPEG umgewandelt“ 1 Datei · 125 KB |
| In PNG umwandeln | JPEG hochkant | OK | 1.1 s | 3024×4032, 12,3 MB |
| In PNG umwandeln | PDF → ein Bild pro Seite | OK | 0.4 s |  |
| Alles zu einer PDF | 3 Bilder + 2 PDFs | FEHLER | 0.3 s | InvalidOperationException: The document was already saved and cannot be modified anymore. Saving a document converts its in-memory representation into a PDF file or stream. This can only be done once. After that process the in-memory representation is outdated and protected against further modification. |
| Alles zu einer PDF | Word-Datei (ohne Office) | FEHLER | 0.1 s | InvalidOperationException: The document was already saved and cannot be modified anymore. Saving a document converts its in-memory representation into a PDF file or stream. This can only be done once. After that process the in-memory representation is outdated and protected against further modification. |
| Metadaten entfernen | JPEG: GPS, Kamera, Autor | OK | 0.1 s | 4,4 MB → 4,4 MB |
| Metadaten entfernen | PNG-Textfelder | OK | 0.0 s |  |
| Metadaten entfernen | PDF: Autor und Ersteller | OK | 0.0 s | Autor danach:  |
| Metadaten entfernen | Word: Autor und Firma | OK | 0.0 s |  |
| Schwärzen | Sensibles im Bild | OK | 0.5 s | „10 Stellen geschwärzt“ 1 Datei · 25 KB · Warnungen: Bitte vor dem Versand kurz prüfen – Texterkennung ist nie perfekt. |
| Schwärzen | Sensibles in PDF | OK | 0.5 s | „10 Stellen geschwärzt“ 1 Datei · 143 KB · Warnungen: Bitte vor dem Versand kurz prüfen – Texterkennung ist nie perfekt. |
| Schwärzen | Alles schwärzen (Bild) | OK | 0.1 s | „23 Stellen geschwärzt“ 1 Datei · 5 KB · Warnungen: Bitte vor dem Versand kurz prüfen – Texterkennung ist nie perfekt. |
| Als ZIP packen | Ordner | OK | 0.0 s | Urlaub/Notizen.txt, Urlaub/Reiseplan.docx, Urlaub/Strand_1.jpg, Urlaub/Strand_2.jpg, Urlaub/Tag 2/Strand_3.jpg, Urlaub/Tag 2/Strand_4.jpg |
| Als ZIP packen | Zwei Dateien | OK | 0.0 s |  |
| Oberfläche & System | Zitrone mit Liquid Glass zeichnen | OK | 0.2 s | Glas in 66 ms berechnet, Bild: bilder/zitrone.png |
| Oberfläche & System | Ziehen & Ablegen: normale Dateien | OK | 0.0 s |  |
| Oberfläche & System | Ziehen & Ablegen: Anhang aus Outlook (virtuell) | OK | 0.0 s |  |
| Oberfläche & System | Zwischenablage (Strg+V) | OK | 0.0 s |  |
| Oberfläche & System | „Senden an“-Einträge | OK | 0.1 s |  |
| Oberfläche & System | Einstellungen speichern und laden | OK | 0.0 s |  |

## Fehlerdetails
### Alles zu einer PDF / 3 Bilder + 2 PDFs
```
InvalidOperationException: The document was already saved and cannot be modified anymore. Saving a document converts its in-memory representation into a PDF file or stream. This can only be done once. After that process the in-memory representation is outdated and protected against further modification.
   at PdfSharp.Pdf.PdfDocument.EnsureNotYetSaved()
   at PdfSharp.Pdf.PdfDocument.get_PageCount()
   at Zytrus.Core.ActionRunner.ToPdfAsync(IReadOnlyList`1 paths, String workDir, IProgress`1 progress, CancellationToken ct)
   at Zytrus.Core.ActionRunner.RunAsync(ProcessAction action, IReadOnlyList`1 paths, IProgress`1 progress, CancellationToken ct)
   at Zytrus.SelfTest.Tests.<>c__DisplayClass10_0.<<ToPdfCases>b__0>d.MoveNext() in D:\a\Mandarine\Mandarine\tests\Zytrus.SelfTest\Program.cs:line 599
--- End of stack trace from previous location ---
   at Zytrus.SelfTest.Harness.Execute(String area, String name, Func`2 body, Boolean onWorker) in D:\a\Mandarine\Mandarine\tests\Zytrus.SelfTest\Harness.cs:line 92
```
### Alles zu einer PDF / Word-Datei (ohne Office)
```
InvalidOperationException: The document was already saved and cannot be modified anymore. Saving a document converts its in-memory representation into a PDF file or stream. This can only be done once. After that process the in-memory representation is outdated and protected against further modification.
   at PdfSharp.Pdf.PdfDocument.EnsureNotYetSaved()
   at PdfSharp.Pdf.PdfDocument.get_PageCount()
   at Zytrus.Core.ActionRunner.ToPdfAsync(IReadOnlyList`1 paths, String workDir, IProgress`1 progress, CancellationToken ct)
   at Zytrus.Core.ActionRunner.RunAsync(ProcessAction action, IReadOnlyList`1 paths, IProgress`1 progress, CancellationToken ct)
   at Zytrus.SelfTest.Tests.<>c__DisplayClass10_0.<<ToPdfCases>b__1>d.MoveNext() in D:\a\Mandarine\Mandarine\tests\Zytrus.SelfTest\Program.cs:line 612
--- End of stack trace from previous location ---
   at Zytrus.SelfTest.Harness.Execute(String area, String name, Func`2 body, Boolean onWorker) in D:\a\Mandarine\Mandarine\tests\Zytrus.SelfTest\Harness.cs:line 92
```

## Zytrus-Protokoll (Ende)
```
2026-12-09 11:06:52  PDF: 6 images re-encoded at 200 dpi / Q80
2026-12-09 11:07:12  PDF: 6 images re-encoded at 200 dpi / Q80
2026-12-09 11:07:24  PDF: 6 images re-encoded at 200 dpi / Q80
2026-12-09 11:07:33  Word.Application is not installed.
2026-12-09 11:07:35  Word.Application is not installed.
2026-12-09 11:07:36  Saved 1 virtual file(s) to C:\Users\runneradmin\AppData\Local\Temp\Zytrus\drops\0658c1b3c4
```
