using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Zytrus.Processing;

namespace Zytrus.SelfTest;

/// <summary>
/// Generates every test file on the fly (nothing third-party, nothing personal): photo-like JPEGs with EXIF/GPS,
/// PNGs, TIFF/BMP, PDFs (scan-like and text), a Word file, a CSV, a folder and a zip.
/// Anything drawn with WPF text must be created on the STA main thread.
/// </summary>
internal static class Samples
{
    /// <summary>Planted in every metadata field we can reach; must not survive "metadata removal".</summary>
    public const string Marker = "ZYTRUS-GEHEIM-4711";

    public static readonly string[] SensitiveLines =
    {
        "Rechnung Nr. 2026-118",
        "Kontakt: max.mustermann@example.com",
        "IBAN: DE89 3704 0044 0532 0130 00",
        "Telefon: +49 151 23456789",
        "Dies ist ein Testdokument ohne echte Daten."
    };

    // ---- pixels --------------------------------------------------------------------------------

    /// <summary>Photo-like pixels: smooth gradients, fine texture and sensor-like noise, so JPEG sizes match real phone photos.</summary>
    public static BitmapSource Photo(int width, int height, int seed, int noise = 8)
    {
        var px = new byte[width * height * 3];
        var sx = new double[width];
        var cx = new double[width];
        var tx = new double[width];
        for (int x = 0; x < width; x++)
        {
            double f = x / (double)width;
            sx[x] = Math.Sin(f * 6.1 + seed);
            cx[x] = Math.Cos(f * 3.7 - seed * 0.5);
            tx[x] = Math.Sin(f * 140 + seed);
        }

        uint state = 2463534242u ^ (uint)(seed * 7919 + 17);
        int span = 2 * noise + 1;
        for (int y = 0; y < height; y++)
        {
            double f = y / (double)height;
            double sy = Math.Sin(f * 4.3 - seed), cy = Math.Cos(f * 5.9 + seed * 0.3), ty = Math.Cos(f * 110 - seed);
            int row = y * width * 3;
            for (int x = 0; x < width; x++)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                int n = (int)(state % (uint)span) - noise;
                double texture = 18 * tx[x] * ty;
                int i = row + x * 3;
                px[i] = Clamp(105 + 55 * cx[x] + 35 * sy + texture + n);
                px[i + 1] = Clamp(120 + 50 * sx[x] * cy + 30 * sy + texture + n);
                px[i + 2] = Clamp(135 + 60 * sx[x] + 40 * cy + texture + n);
            }
        }

        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr24, null, px, width * 3);
        bitmap.Freeze();
        return bitmap;
    }

    static byte Clamp(double v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : v);

    /// <summary>Black text on white (for OCR / redaction). STA only.</summary>
    public static BitmapSource TextImage(int width, int height, IEnumerable<string> lines, double fontSize)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));
            var face = new Typeface("Segoe UI");
            double y = fontSize;
            foreach (var line in lines)
            {
                var text = new FormattedText(line, CultureInfo.GetCultureInfo("de-DE"), FlowDirection.LeftToRight, face, fontSize, Brushes.Black, 1.0);
                dc.DrawText(text, new Point(fontSize, y));
                y += fontSize * 1.9;
            }
        }
        return Flatten(Render(visual, width, height));
    }

    /// <summary>Screenshot-like picture: flat panels, a toolbar and text. STA only.</summary>
    public static BitmapSource Screenshot(int width, int height)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3)), null, new Rect(0, 0, width, height));
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x20, 0x5E, 0xA8)), null, new Rect(0, 0, width, 64));
            dc.DrawRectangle(Brushes.White, new Pen(Brushes.LightGray, 1), new Rect(40, 110, width * 0.55, height - 170));
            dc.DrawRectangle(new LinearGradientBrush(Colors.Orange, Colors.MediumVioletRed, 30), null, new Rect(width * 0.62, 110, width * 0.33, height * 0.45));
            var face = new Typeface("Segoe UI");
            for (int i = 0; i < 18; i++)
            {
                var text = new FormattedText($"Zeile {i + 1}: Projektstatus, Termine und Notizen für die Besprechung am Montag",
                    CultureInfo.GetCultureInfo("de-DE"), FlowDirection.LeftToRight, face, 18, Brushes.Black, 1.0);
                dc.DrawText(text, new Point(60, 130 + i * 44));
            }
        }
        return Flatten(Render(visual, width, height));
    }

    /// <summary>Logo with a transparent background (real alpha). STA only.</summary>
    public static BitmapSource TransparentLogo(int size)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawEllipse(new RadialGradientBrush(Color.FromRgb(0xFF, 0xF0, 0x7A), Color.FromRgb(0xF2, 0xC2, 0x1C)), null,
                new Point(size / 2.0, size / 2.0), size * 0.42, size * 0.42);
            dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(160, 60, 120, 40)), size * 0.03),
                new Point(size / 2.0, size / 2.0), size * 0.30, size * 0.30);
        }
        var rendered = Render(visual, size, size);
        var bgra = new FormatConvertedBitmap(rendered, PixelFormats.Bgra32, null, 0);
        var copy = new WriteableBitmap(bgra);
        copy.Freeze();
        return copy;
    }

    static RenderTargetBitmap Render(Visual visual, int width, int height)
    {
        var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        target.Freeze();
        return target;
    }

    static BitmapSource Flatten(BitmapSource source)
    {
        var converted = new WriteableBitmap(new FormatConvertedBitmap(source, PixelFormats.Bgr24, null, 0));
        converted.Freeze();
        return converted;
    }

    // ---- image files ---------------------------------------------------------------------------

    /// <summary>
    /// JPEG like a phone writes it: EXIF with camera, artist, GPS position and an orientation flag, plus an XMP packet
    /// and a comment. The segments are built by hand (WIC refuses to write some of them from scratch).
    /// </summary>
    public static void WriteJpeg(string path, BitmapSource image, int quality, ushort orientation = 1, bool privateData = false)
    {
        var jpeg = ImageCodec.EncodeJpeg(image, quality);
        if (!privateData && orientation == 1)
        {
            File.WriteAllBytes(path, jpeg);
            return;
        }

        var segments = new List<byte[]> { ExifSegment(orientation, privateData) };
        if (privateData)
        {
            var xmp = Encoding.ASCII.GetBytes("http://ns.adobe.com/xap/1.0/\0").Concat(Encoding.UTF8.GetBytes(
                "<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\">" +
                "<rdf:Description xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:creator><rdf:Seq><rdf:li>" + Marker +
                "</rdf:li></rdf:Seq></dc:creator></rdf:Description></rdf:RDF></x:xmpmeta>")).ToArray();
            segments.Add(Segment(0xE1, xmp));
            segments.Add(Segment(0xFE, Encoding.ASCII.GetBytes("Aufgenommen von " + Marker)));
        }

        // Insert after SOI and the JFIF APP0 segment the encoder writes.
        int insertAt = 2;
        if (jpeg.Length > 6 && jpeg[2] == 0xFF && jpeg[3] == 0xE0) insertAt = 4 + ((jpeg[4] << 8) | jpeg[5]);
        using var output = new MemoryStream(jpeg.Length + 2048);
        output.Write(jpeg, 0, insertAt);
        foreach (var segment in segments) output.Write(segment, 0, segment.Length);
        output.Write(jpeg, insertAt, jpeg.Length - insertAt);
        File.WriteAllBytes(path, output.ToArray());
    }

    static byte[] Segment(byte marker, byte[] payload)
    {
        int length = payload.Length + 2;
        return new byte[] { 0xFF, marker, (byte)(length >> 8), (byte)length }.Concat(payload).ToArray();
    }

    sealed record IfdEntry(ushort Tag, ushort Type, uint Count, byte[] Data);

    /// <summary>APP1 "Exif": IFD0 (make, orientation, artist, GPS pointer) and a GPS IFD (52.52° N, 13.41° E). Big-endian.</summary>
    static byte[] ExifSegment(ushort orientation, bool privateData)
    {
        static byte[] Ascii(string text) => Encoding.ASCII.GetBytes(text + "\0");
        static byte[] U16(ushort v) => new[] { (byte)(v >> 8), (byte)v };
        static byte[] U32(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
        static byte[] Rationals(params (uint N, uint D)[] values) => values.SelectMany(r => U32(r.N).Concat(U32(r.D))).ToArray();

        var ifd0 = new List<IfdEntry>();
        var gps = new List<IfdEntry>();
        if (privateData) ifd0.Add(new IfdEntry(0x010F, 2, 17, Ascii("ZytrusTestKamera")));
        ifd0.Add(new IfdEntry(0x0112, 3, 1, U16(orientation)));
        if (privateData)
        {
            var artist = Ascii(Marker);
            ifd0.Add(new IfdEntry(0x013B, 2, (uint)artist.Length, artist));
            ifd0.Add(new IfdEntry(0x8825, 4, 1, U32(0))); // GPS IFD offset, filled in below
            gps.Add(new IfdEntry(0x0000, 1, 4, new byte[] { 2, 2, 0, 0 }));
            gps.Add(new IfdEntry(0x0001, 2, 2, Ascii("N")));
            gps.Add(new IfdEntry(0x0002, 5, 3, Rationals((52, 1), (31, 1), (1234, 100))));
            gps.Add(new IfdEntry(0x0003, 2, 2, Ascii("E")));
            gps.Add(new IfdEntry(0x0004, 5, 3, Rationals((13, 1), (24, 1), (5678, 100))));
        }

        int ifd0Offset = 8;
        int gpsOffset = ifd0Offset + 2 + ifd0.Count * 12 + 4;
        int dataOffset = gpsOffset + (gps.Count > 0 ? 2 + gps.Count * 12 + 4 : 0);
        int pointer = ifd0.FindIndex(e => e.Tag == 0x8825);
        if (pointer >= 0) ifd0[pointer] = ifd0[pointer] with { Data = U32((uint)gpsOffset) };

        var tiff = new List<byte>();
        var data = new List<byte>();
        tiff.AddRange(new byte[] { 0x4D, 0x4D, 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08 });

        void WriteIfd(List<IfdEntry> entries)
        {
            tiff.AddRange(U16((ushort)entries.Count));
            foreach (var e in entries)
            {
                tiff.AddRange(U16(e.Tag));
                tiff.AddRange(U16(e.Type));
                tiff.AddRange(U32(e.Count));
                if (e.Data.Length <= 4)
                {
                    tiff.AddRange(e.Data);
                    for (int i = e.Data.Length; i < 4; i++) tiff.Add(0);
                }
                else
                {
                    tiff.AddRange(U32((uint)(dataOffset + data.Count)));
                    data.AddRange(e.Data);
                    if (data.Count % 2 == 1) data.Add(0);
                }
            }
            tiff.AddRange(U32(0)); // no next IFD
        }

        WriteIfd(ifd0);
        if (gps.Count > 0) WriteIfd(gps);
        tiff.AddRange(data);

        var payload = Encoding.ASCII.GetBytes("Exif\0\0").Concat(tiff).ToArray();
        return Segment(0xE1, payload);
    }

    /// <summary>PNG, optionally with a tEXt chunk holding the marker.</summary>
    public static void WritePng(string path, BitmapSource image, string? textMarker = null)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        var bytes = ms.ToArray();
        if (textMarker != null) bytes = InsertPngText(bytes, "Author", textMarker);
        File.WriteAllBytes(path, bytes);
    }

    public static void WriteTiff(string path, BitmapSource image)
    {
        var encoder = new TiffBitmapEncoder { Compression = TiffCompressOption.None };
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    public static void WriteBmp(string path, BitmapSource image)
    {
        var encoder = new BmpBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    static byte[] InsertPngText(byte[] png, string key, string value)
    {
        const int afterHeader = 8 + 25; // signature + IHDR chunk (always first, 13 data bytes)
        var data = Encoding.Latin1.GetBytes(key + "\0" + value);
        var chunk = new byte[12 + data.Length];
        WriteBigEndian(chunk, 0, (uint)data.Length);
        Encoding.ASCII.GetBytes("tEXt").CopyTo(chunk, 4);
        data.CopyTo(chunk, 8);
        WriteBigEndian(chunk, 8 + data.Length, Crc32(chunk, 4, 4 + data.Length));
        return png.Take(afterHeader).Concat(chunk).Concat(png.Skip(afterHeader)).ToArray();
    }

    static void WriteBigEndian(byte[] buffer, int offset, uint value)
    {
        buffer[offset] = (byte)(value >> 24);
        buffer[offset + 1] = (byte)(value >> 16);
        buffer[offset + 2] = (byte)(value >> 8);
        buffer[offset + 3] = (byte)value;
    }

    static uint Crc32(byte[] data, int offset, int count)
    {
        uint crc = 0xFFFFFFFF;
        for (int i = offset; i < offset + count; i++)
        {
            crc ^= data[i];
            for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        }
        return ~crc;
    }

    // ---- PDFs ----------------------------------------------------------------------------------

    /// <summary>A scanned document: every page one big JPEG (what scanner apps produce).</summary>
    public static void WriteScanPdf(string path, int pages, int seed)
    {
        var writer = new MiniPdfWriter();
        for (int i = 0; i < pages; i++)
        {
            var page = Photo(2480, 3508, seed + i);
            writer.AddJpegPage(ImageCodec.EncodeJpeg(page, 95), page.PixelWidth, page.PixelHeight, 595, 842);
        }
        writer.Save(path);
    }

    /// <summary>
    /// Two pages: real text (Helvetica, with e-mail/IBAN/phone for the redaction test) and a Flate-compressed RGB
    /// image (the other image type the PDF compressor handles). Info dictionary carries the marker.
    /// </summary>
    public static void WriteTextPdf(string path, BitmapSource flateImage)
    {
        var pdf = new PdfBuilder();
        int catalog = pdf.Reserve(), pages = pdf.Reserve(), font = pdf.Reserve(), info = pdf.Reserve();
        int page1 = pdf.Reserve(), content1 = pdf.Reserve(), page2 = pdf.Reserve(), content2 = pdf.Reserve(), image = pdf.Reserve();

        pdf.Set(catalog, $"<< /Type /Catalog /Pages {pages} 0 R >>");
        pdf.Set(pages, $"<< /Type /Pages /Kids [{page1} 0 R {page2} 0 R] /Count 2 >>");
        pdf.Set(font, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        pdf.Set(info, $"<< /Title (Testdokument) /Author ({Marker}) /Creator ({Marker}) /Producer (Zytrus Selbsttest) >>");

        var text = new StringBuilder("BT /F1 16 Tf 72 760 Td 30 TL\n");
        foreach (var line in SensitiveLines) text.Append('(').Append(PdfEscape(line)).Append(") Tj T*\n");
        text.Append("ET\n");
        pdf.Set(page1, $"<< /Type /Page /Parent {pages} 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 {font} 0 R >> >> /Contents {content1} 0 R >>");
        pdf.SetStream(content1, "", Encoding.ASCII.GetBytes(text.ToString()));

        var rgb = new FormatConvertedBitmap(flateImage, PixelFormats.Rgb24, null, 0);
        var raw = new byte[rgb.PixelWidth * rgb.PixelHeight * 3];
        rgb.CopyPixels(raw, rgb.PixelWidth * 3, 0);
        byte[] deflated;
        using (var ms = new MemoryStream())
        {
            using (var z = new ZLibStream(ms, CompressionLevel.Optimal, leaveOpen: true)) z.Write(raw, 0, raw.Length);
            deflated = ms.ToArray();
        }
        double w = 500, h = 500.0 * rgb.PixelHeight / rgb.PixelWidth;
        pdf.Set(page2, $"<< /Type /Page /Parent {pages} 0 R /MediaBox [0 0 595 842] /Resources << /XObject << /Im1 {image} 0 R >> >> /Contents {content2} 0 R >>");
        pdf.SetStream(content2, "", Encoding.ASCII.GetBytes(FormattableString.Invariant($"q {w:0.##} 0 0 {h:0.##} 47 {800 - h:0.##} cm /Im1 Do Q\n")));
        pdf.SetStream(image, $"/Type /XObject /Subtype /Image /Width {rgb.PixelWidth} /Height {rgb.PixelHeight} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /FlateDecode", deflated);

        pdf.Save(path, catalog, info);
    }

    static string PdfEscape(string s) => s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

    sealed class PdfBuilder
    {
        readonly List<byte[]> _objects = new();

        public int Reserve()
        {
            _objects.Add(Array.Empty<byte>());
            return _objects.Count;
        }

        public void Set(int number, string body) => _objects[number - 1] = Encoding.Latin1.GetBytes(body);

        public void SetStream(int number, string dictionaryEntries, byte[] data)
        {
            var head = Encoding.Latin1.GetBytes($"<< {dictionaryEntries} /Length {data.Length} >>\nstream\n");
            var tail = Encoding.Latin1.GetBytes("\nendstream");
            _objects[number - 1] = head.Concat(data).Concat(tail).ToArray();
        }

        public void Save(string path, int root, int info)
        {
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            void Ascii(string s)
            {
                var b = Encoding.Latin1.GetBytes(s);
                fs.Write(b, 0, b.Length);
            }

            Ascii("%PDF-1.4\n%âãÏÓ\n");
            var offsets = new long[_objects.Count];
            for (int i = 0; i < _objects.Count; i++)
            {
                offsets[i] = fs.Position;
                Ascii($"{i + 1} 0 obj\n");
                fs.Write(_objects[i], 0, _objects[i].Length);
                Ascii("\nendobj\n");
            }
            long xref = fs.Position;
            Ascii($"xref\n0 {_objects.Count + 1}\n0000000000 65535 f \n");
            foreach (var offset in offsets) Ascii($"{offset:D10} 00000 n \n");
            Ascii($"trailer\n<< /Size {_objects.Count + 1} /Root {root} 0 R /Info {info} 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        }
    }

    // ---- Office --------------------------------------------------------------------------------

    /// <summary>Minimal valid .docx with big photos in word/media and the marker as author.</summary>
    public static void WriteDocx(string path, IReadOnlyList<byte[]> jpegs)
    {
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        Text(zip, "[Content_Types].xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Default Extension=\"jpeg\" ContentType=\"image/jpeg\"/>" +
            "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
            "<Override PartName=\"/docProps/core.xml\" ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/>" +
            "<Override PartName=\"/docProps/app.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.extended-properties+xml\"/>" +
            "</Types>");
        Text(zip, "_rels/.rels",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>" +
            "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties\" Target=\"docProps/core.xml\"/>" +
            "<Relationship Id=\"rId3\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties\" Target=\"docProps/app.xml\"/>" +
            "</Relationships>");

        var rels = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
        for (int i = 0; i < jpegs.Count; i++)
            rels.Append($"<Relationship Id=\"rIdImg{i + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image\" Target=\"media/image{i + 1}.jpeg\"/>");
        rels.Append("</Relationships>");
        Text(zip, "word/_rels/document.xml.rels", rels.ToString());

        Text(zip, "word/document.xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>" +
            "<w:p><w:r><w:t>Bericht mit Fotos – Testdatei des Zytrus-Selbsttests.</w:t></w:r></w:p>" +
            "<w:sectPr/></w:body></w:document>");
        Text(zip, "docProps/core.xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<cp:coreProperties xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\" " +
            "xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:dcterms=\"http://purl.org/dc/terms/\" " +
            "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">" +
            $"<dc:title>Bericht</dc:title><dc:creator>{Marker}</dc:creator><cp:lastModifiedBy>{Marker}</cp:lastModifiedBy>" +
            "</cp:coreProperties>");
        Text(zip, "docProps/app.xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Properties xmlns=\"http://schemas.openxmlformats.org/officeDocument/2006/extended-properties\">" +
            $"<Application>Zytrus Selbsttest</Application><Company>{Marker}</Company></Properties>");

        for (int i = 0; i < jpegs.Count; i++)
        {
            var entry = zip.CreateEntry($"word/media/image{i + 1}.jpeg", CompressionLevel.NoCompression);
            using var s = entry.Open();
            s.Write(jpegs[i], 0, jpegs[i].Length);
        }
    }

    static void Text(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var s = entry.Open();
        var bytes = new UTF8Encoding(false).GetBytes(content);
        s.Write(bytes, 0, bytes.Length);
    }

    // ---- other ---------------------------------------------------------------------------------

    /// <summary>Big but well compressible table (exports from accounting tools look like this).</summary>
    public static void WriteCsv(string path, long approximateBytes)
    {
        using var writer = new StreamWriter(path, false, new UTF8Encoding(false));
        writer.WriteLine("Datum;Kunde;Artikel;Menge;Preis;Währung");
        var rng = new Random(42);
        long written = 0;
        int row = 0;
        while (written < approximateBytes)
        {
            var line = $"2026-{1 + row % 12:00}-{1 + row % 28:00};Kunde {10000 + rng.Next(5000)};Artikel {rng.Next(900)};{1 + rng.Next(20)};{rng.Next(1, 500)},{rng.Next(100):00};EUR";
            writer.WriteLine(line);
            written += line.Length + 2;
            row++;
        }
    }
}
