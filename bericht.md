# Zytrus – Selbsttest auf Windows

Commit `27702e50bd5a3b1560e841a61c2d5383aa8b37af` · 2026-12-09 11:52 UTC

**43 OK · 2 Hinweise · 0 Fehler · 0 übersprungen**

## Umgebung
- Windows: Microsoft Windows 10.0.26100 (X64)
- .NET: .NET 10.0.16
- Texterkennung (OCR): en-US
- Microsoft Office: nicht installiert
- Testdateien: IMG_4711.jpg 4,4 MB, 12 Fotos zusammen 52,4 MB, Scan_6_Seiten.pdf 18,9 MB, Rechnung.pdf 4,5 MB, Bericht.docx 8,7 MB, scan.tif 12,4 MB, Export.csv 25,0 MB, Videos: clip_hochkant.mov 43,5 MB, clip_kurz.mp4 9,8 MB, clip_60fps.mp4 9,7 MB

## Ergebnisse

| Bereich | Test | Ergebnis | Dauer | Details |
|---|---|---|---|---|
| E-Mail (17 MB) | Handyfoto 12 MP mit GPS, hochkant | OK | 0.4 s | „1 Datei bereit“ 4,4 MB → 949 KB · 4,4 MB → 949 KB |
| E-Mail (17 MB) | 12 Fotos (~55 MB) → ZIP unter 17 MB | OK | 1.6 s | „ZIP bereit · 12 Dateien“ 52,4 MB → 11,1 MB · 52,4 MB → 11,1 MB |
| E-Mail (17 MB) | Ordner „Urlaub“ (Fotos, Word, Text) | OK | 0.7 s | „ZIP bereit · 6 Dateien“ 26,2 MB → 4,2 MB · Urlaub/Notizen.txt, Urlaub/Reiseplan.docx, Urlaub/Strand_1.jpg, Urlaub/Strand_2.jpg, Urlaub/Tag 2/Strand_3.jpg, Urlaub/Tag 2/Strand_4.jpg |
| E-Mail (17 MB) | ZIP-Datei mit Fotos | OK | 0.8 s | „ZIP bereit · 6 Dateien“ 26,2 MB → 4,2 MB |
| E-Mail (17 MB) | Scan-PDF 6 Seiten | OK | 1.0 s | „1 Datei bereit“ 18,9 MB → 2,1 MB · 18,9 MB → 2,1 MB |
| E-Mail (17 MB) | PDF mit Text und Bild | OK | 0.1 s | „1 Datei bereit“ 4,5 MB → 158 KB · 4,5 MB → 158 KB |
| E-Mail (17 MB) | Word-Datei mit 2 Fotos | OK | 0.3 s | „1 Datei bereit“ 8,7 MB → 531 KB · 8,7 MB → 531 KB |
| E-Mail (17 MB) | Kleines Bild (100 KB) | OK | 0.0 s | „Schon optimal“ 63 KB – kleiner geht’s nicht ohne Qualitätsverlust, Original wird verwendet |
| E-Mail (17 MB) | PNG-Bildschirmfoto | OK | 0.0 s | „1 Datei bereit“ 165 KB → 165 KB · Bildschirmfoto_email.png: 165 KB → 165 KB |
| E-Mail (17 MB) | PNG mit Transparenz | OK | 0.1 s | „Schon optimal“ 293 KB – kleiner geht’s nicht ohne Qualitätsverlust, Original wird verwendet |
| E-Mail (17 MB) | TIFF und BMP → JPEG | OK | 0.1 s | „2 Dateien bereit“ 15,5 MB → 904 KB |
| E-Mail (17 MB) | Große CSV-Tabelle (25 MB) | OK | 1.2 s | „ZIP bereit · 1 Datei“ 25,0 MB → 5,9 MB · Export_email.zip 5,9 MB |
| E-Mail (17 MB) | Video 30 s Full HD, hochkant (MOV) | OK | 9.7 s | „1 Datei bereit“ 43,5 MB → 15,8 MB · 43,5 MB → 15,8 MB, 1280×720, Drehung 270° (Quelle 270°), 30 fps, Ton: ja |
| E-Mail (17 MB) | Kurzes Video mit hoher Bitrate (passt schon) | OK | 1.9 s | „1 Datei bereit“ 9,8 MB → 4,0 MB · 9,8 MB → 4,0 MB |
| E-Mail (17 MB) | Video 60 fps ohne Ton, Ziel 3 MB | OK | 2.1 s | „1 Datei bereit“ 9,7 MB → 2,9 MB · 9,7 MB → 2,9 MB, 30 fps |
| E-Mail (17 MB) | Video 30 s mit Ton, knappes Ziel 2 MB | OK | 5.6 s | „1 Datei bereit“ 43,5 MB → 1,9 MB · 1,9 MB, 640×360 |
| E-Mail (17 MB) | Gemischt: Foto, PDF, Word, Video | OK | 9.6 s | „4 Dateien bereit“ 75,5 MB → 15,9 MB · 75,5 MB → 15,9 MB in 4 Datei(en) |
| Extra klein (6 MB) | Handyfoto 12 MP | OK | 0.2 s | „1 Datei bereit“ 4,4 MB → 92 KB · 4,4 MB → 92 KB, 1200×1600 |
| Extra klein (6 MB) | 12 Fotos | OK | 1.2 s | „ZIP bereit · 12 Dateien“ 52,4 MB → 1,1 MB |
| Extra klein (6 MB) | Scan-PDF 6 Seiten | OK | 0.6 s | „1 Datei bereit“ 18,9 MB → 419 KB · 18,9 MB → 419 KB |
| Extra klein (6 MB) | Video 30 s Full HD | OK | 8.2 s | „1 Datei bereit“ 43,5 MB → 5,6 MB · 5,6 MB, 960×540 |
| In JPEG umwandeln | PNG mit Transparenz | OK | 0.1 s | „In JPEG umgewandelt“ 1 Datei · 109 KB |
| In JPEG umwandeln | TIFF | OK | 0.1 s | 12,4 MB → 1,2 MB |
| In JPEG umwandeln | PDF → ein Bild pro Seite | OK | 1.1 s | „In JPEG umgewandelt“ 2 Dateien · 184 KB |
| In JPEG umwandeln | Word-Datei (ohne Office) | HINWEIS | 0.2 s | „In JPEG umgewandelt“ 1 Datei · 67 KB · Warnungen: Bericht.docx: Microsoft Office nicht gefunden – nur Vorschaubild. · ⚠ Ohne Office nur Vorschaubild |
| In JPEG umwandeln | Video → Vorschaubild | OK | 0.2 s | „In JPEG umgewandelt“ 1 Datei · 125 KB |
| In PNG umwandeln | JPEG hochkant | OK | 1.0 s | 3024×4032, 12,3 MB |
| In PNG umwandeln | PDF → ein Bild pro Seite | OK | 0.3 s |  |
| Alles zu einer PDF | 3 Bilder + 2 PDFs | OK | 0.5 s | „PDF mit 11 Seiten erstellt“ 24,4 MB · 11 Seiten, 24,4 MB |
| Alles zu einer PDF | Word-Datei (ohne Office) | HINWEIS | 0.2 s | „PDF mit 1 Seite erstellt“ 63 KB · Warnungen: Bericht.docx: Microsoft Office nicht gefunden – nur Vorschaubild. · ⚠ Ohne Office nur Vorschaubild |
| Metadaten entfernen | JPEG: GPS, Kamera, Autor | OK | 0.1 s | 4,4 MB → 4,4 MB |
| Metadaten entfernen | PNG-Textfelder | OK | 0.0 s |  |
| Metadaten entfernen | PDF: Autor und Ersteller | OK | 0.0 s | Autor danach:  |
| Metadaten entfernen | Word: Autor und Firma | OK | 0.1 s |  |
| Schwärzen | Sensibles im Bild | OK | 1.0 s | „10 Stellen geschwärzt“ 1 Datei · 25 KB · Warnungen: Bitte vor dem Versand kurz prüfen – Texterkennung ist nie perfekt. |
| Schwärzen | Sensibles in PDF | OK | 0.5 s | „10 Stellen geschwärzt“ 1 Datei · 143 KB · Warnungen: Bitte vor dem Versand kurz prüfen – Texterkennung ist nie perfekt. |
| Schwärzen | Alles schwärzen (Bild) | OK | 0.0 s | „23 Stellen geschwärzt“ 1 Datei · 5 KB · Warnungen: Bitte vor dem Versand kurz prüfen – Texterkennung ist nie perfekt. |
| Als ZIP packen | Ordner | OK | 0.0 s | Urlaub/Notizen.txt, Urlaub/Reiseplan.docx, Urlaub/Strand_1.jpg, Urlaub/Strand_2.jpg, Urlaub/Tag 2/Strand_3.jpg, Urlaub/Tag 2/Strand_4.jpg |
| Als ZIP packen | Zwei Dateien | OK | 0.0 s |  |
| Oberfläche & System | Zitrone mit Liquid Glass zeichnen | OK | 0.2 s | Glas in 72 ms berechnet, Bild: bilder/zitrone.png |
| Oberfläche & System | Ziehen & Ablegen: normale Dateien | OK | 0.0 s |  |
| Oberfläche & System | Ziehen & Ablegen: Anhang aus Outlook (virtuell) | OK | 0.0 s |  |
| Oberfläche & System | Zwischenablage (Strg+V) | OK | 0.0 s |  |
| Oberfläche & System | „Senden an“-Einträge | OK | 0.1 s |  |
| Oberfläche & System | Einstellungen speichern und laden | OK | 0.0 s |  |

## Zytrus-Protokoll (Ende)
```
2026-12-09 11:52:11  PDF: 6 images re-encoded at 200 dpi / Q80
2026-12-09 11:52:11  PDF: 1 images re-encoded at 200 dpi / Q80
2026-12-09 11:52:33  PDF: 6 images re-encoded at 200 dpi / Q80
2026-12-09 11:52:44  PDF: 6 images re-encoded at 120 dpi / Q68
2026-12-09 11:52:53  Word.Application is not installed.
2026-12-09 11:52:56  Word.Application is not installed.
2026-12-09 11:52:58  Saved 1 virtual file(s) to C:\Users\runneradmin\AppData\Local\Temp\Zytrus\drops\dd4d3ef76c
```
