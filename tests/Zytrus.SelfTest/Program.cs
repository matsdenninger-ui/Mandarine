using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Zytrus.Core;
using Zytrus.Native;
using Zytrus.Processing;
using Zytrus.UI;

namespace Zytrus.SelfTest;

/// <summary>
/// Runs every Zytrus function against generated files on a real Windows machine and writes a German report.
/// Usage: Zytrus.SelfTest &lt;report folder&gt; [video folder] [work folder]
/// The work folder must not be inside %TEMP% – Zytrus deliberately never writes results into temp folders.
/// </summary>
internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        string reportDir = Path.GetFullPath(args.Length > 0 ? args[0] : "selftest-bericht");
        string videoDir = args.Length > 1 ? Path.GetFullPath(args[1]) : "";
        string workRoot = Path.GetFullPath(args.Length > 2 ? args[2] : "selftest-arbeit");
        string commit = Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "lokal";

        if (Directory.Exists(workRoot)) Directory.Delete(workRoot, true);
        Directory.CreateDirectory(reportDir);
        string pictures = Path.Combine(reportDir, "bilder");
        Directory.CreateDirectory(pictures);
        try { File.Delete(Log.FilePath); } catch { }

        SettingsStore.Load();
        ApplyTestSettings();

        var environment = DescribeEnvironment();
        foreach (var line in environment) Console.WriteLine("Umgebung: " + line);

        Console.WriteLine("Erzeuge Testdateien …");
        var watch = Stopwatch.StartNew();
        var s = SampleSet.Create(Path.Combine(workRoot, "testdateien"), videoDir);
        Console.WriteLine($"Testdateien fertig nach {watch.Elapsed.TotalSeconds:0} s");
        foreach (var line in s.Describe()) Console.WriteLine("  " + line);
        environment.Add("Testdateien: " + string.Join(", ", s.Describe()));

        var h = new Harness(Path.Combine(workRoot, "faelle"));
        Tests.All(h, s, pictures);

        var logTail = File.Exists(Log.FilePath) ? File.ReadAllLines(Log.FilePath).TakeLast(200) : new[] { "(kein Protokoll)" };
        h.WriteReport(Path.Combine(reportDir, "bericht.md"), commit, environment, logTail);
        int failures = h.Results.Count(r => r.Outcome == Outcome.Fehler);
        Console.WriteLine($"Fertig: {h.Results.Count} Tests, {failures} Fehler.");
        Console.Out.Flush();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown();
        return failures;
    }

    internal static void ApplyTestSettings() => SettingsStore.Update(x =>
    {
        x.RevealInExplorer = false;
        x.CopyToClipboard = false;
        x.PlaySound = false;
        x.Output = OutputLocation.NextToOriginal;
    }, save: false);

    static List<string> DescribeEnvironment()
    {
        var list = new List<string>
        {
            $"Windows: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})",
            $".NET: {RuntimeInformation.FrameworkDescription}"
        };
        try
        {
            var languages = Windows.Media.Ocr.OcrEngine.AvailableRecognizerLanguages.Select(l => l.LanguageTag).ToList();
            list.Add("Texterkennung (OCR): " + (languages.Count > 0 ? string.Join(", ", languages) : "keine Sprache installiert"));
        }
        catch (Exception ex)
        {
            list.Add("Texterkennung (OCR): nicht verfügbar – " + ex.Message);
        }
        list.Add("Microsoft Office: " + (Type.GetTypeFromProgID("Word.Application") != null ? "installiert" : "nicht installiert"));
        return list;
    }
}

/// <summary>All generated test files.</summary>
internal sealed class SampleSet
{
    public string Photo = "", Small = "", Screenshot = "", Logo = "", Tiff = "", Bmp = "", ScanPdf = "", TextPdf = "",
        Docx = "", Csv = "", Sensitive = "", Folder = "", Zip = "";
    public List<string> Photos = new();
    public string? VideoRotated, VideoShort, Video60;

    public static SampleSet Create(string dir, string videoDir)
    {
        Directory.CreateDirectory(dir);
        var s = new SampleSet();
        string P(string name) => Path.Combine(dir, name);

        // A 12-megapixel phone photo, stored landscape with "rotate 90°" in EXIF, with GPS and camera data.
        s.Photo = P("IMG_4711.jpg");
        Samples.WriteJpeg(s.Photo, Samples.Photo(4032, 3024, 1), 95, orientation: 6, privateData: true);

        var photoDir = P("12_fotos");
        Directory.CreateDirectory(photoDir);
        for (int i = 0; i < 12; i++)
        {
            var path = Path.Combine(photoDir, $"IMG_{5000 + i}.jpg");
            Samples.WriteJpeg(path, Samples.Photo(4032, 3024, 10 + i), 95, privateData: true);
            s.Photos.Add(path);
        }

        s.Small = P("klein.jpg");
        Samples.WriteJpeg(s.Small, Samples.Photo(1024, 768, 5, noise: 3), 80);

        s.Screenshot = P("Bildschirmfoto.png");
        Samples.WritePng(s.Screenshot, Samples.Screenshot(2560, 1440), Samples.Marker);

        s.Logo = P("logo_transparent.png");
        Samples.WritePng(s.Logo, Samples.TransparentLogo(1600));

        s.Tiff = P("scan.tif");
        Samples.WriteTiff(s.Tiff, Samples.Photo(2400, 1800, 7));

        s.Bmp = P("zeichnung.bmp");
        Samples.WriteBmp(s.Bmp, Samples.Photo(1200, 900, 8));

        s.ScanPdf = P("Scan_6_Seiten.pdf");
        Samples.WriteScanPdf(s.ScanPdf, 6, 50);

        s.TextPdf = P("Rechnung.pdf");
        Samples.WriteTextPdf(s.TextPdf, Samples.Photo(1600, 1200, 9, noise: 4));

        s.Docx = P("Bericht.docx");
        Samples.WriteDocx(s.Docx, new[]
        {
            ImageCodec.EncodeJpeg(Samples.Photo(4032, 3024, 30), 95),
            ImageCodec.EncodeJpeg(Samples.Photo(4032, 3024, 31), 95)
        });

        s.Csv = P("Export.csv");
        Samples.WriteCsv(s.Csv, 25L * 1024 * 1024);

        s.Sensitive = P("Kontaktdaten.png");
        Samples.WritePng(s.Sensitive, Samples.TextImage(1500, 520, Samples.SensitiveLines, 34));

        s.Folder = P("Urlaub");
        Directory.CreateDirectory(Path.Combine(s.Folder, "Tag 2"));
        for (int i = 0; i < 4; i++)
        {
            var sub = i < 2 ? s.Folder : Path.Combine(s.Folder, "Tag 2");
            Samples.WriteJpeg(Path.Combine(sub, $"Strand_{i + 1}.jpg"), Samples.Photo(4032, 3024, 40 + i), 95, privateData: true);
        }
        File.Copy(s.Docx, Path.Combine(s.Folder, "Reiseplan.docx"));
        File.WriteAllText(Path.Combine(s.Folder, "Notizen.txt"), "Sonnencreme nicht vergessen.\n", new UTF8Encoding(false));

        s.Zip = P("Urlaub_gepackt.zip");
        ZipFile.CreateFromDirectory(s.Folder, s.Zip, CompressionLevel.Fastest, includeBaseDirectory: true);

        if (Directory.Exists(videoDir))
        {
            string? V(string name) => File.Exists(Path.Combine(videoDir, name)) ? Path.Combine(videoDir, name) : null;
            s.VideoRotated = V("clip_hochkant.mov");
            s.VideoShort = V("clip_kurz.mp4");
            s.Video60 = V("clip_60fps.mp4");
        }
        return s;
    }

    public IEnumerable<string> Describe()
    {
        string D(string? path) => path == null ? "fehlt" : $"{Path.GetFileName(path)} {Format.Size(Inspect.Size(path))}";
        yield return D(Photo);
        yield return $"12 Fotos zusammen {Format.Size(Photos.Sum(Inspect.Size))}";
        yield return D(ScanPdf);
        yield return D(TextPdf);
        yield return D(Docx);
        yield return D(Tiff);
        yield return D(Csv);
        yield return "Videos: " + string.Join(", ", new[] { VideoRotated, VideoShort, Video60 }.Select(D));
    }
}

internal static class Tests
{
    const double Mb = 1024 * 1024;
    static readonly IProgress<JobProgress> Quiet = new NullProgress();

    static Task<JobResult> Run(ProcessAction action, params string[] paths) =>
        ActionRunner.RunAsync(action, paths, Quiet, CancellationToken.None);

    /// <summary>The e-mail pipeline with a custom limit (to force video/ladder paths with small test files).</summary>
    static async Task<JobResult> Email(double targetMb, params string[] paths)
    {
        var work = Path.Combine(Path.GetTempPath(), "Zytrus", "selbsttest_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(work);
        try
        {
            return await EmailPipeline.RunAsync(paths, work, targetMb, Quiet, CancellationToken.None);
        }
        finally
        {
            try { Directory.Delete(work, true); } catch { }
        }
    }

    static string Need(Ctx ctx, string? video)
    {
        if (video == null) ctx.Skip("Testvideo nicht vorhanden (ffmpeg auf dem Testrechner fehlte)");
        return video!;
    }

    static double Ratio(long after, long before) => before == 0 ? 1 : (double)after / before;

    public static void All(Harness h, SampleSet s, string pictures)
    {
        EmailCases(h, s);
        SmallCases(h, s);
        ConvertCases(h, s);
        ToPdfCases(h, s);
        MetadataCases(h, s);
        RedactCases(h, s);
        ZipCases(h, s);
        UiCases(h, s, pictures);
    }

    // ---- E-Mail ----------------------------------------------------------------------------------

    static void EmailCases(Harness h, SampleSet s)
    {
        const string A = "E-Mail (17 MB)";
        long limit = (long)(17 * Mb);

        h.Job(A, "Handyfoto 12 MP mit GPS, hochkant", async ctx =>
        {
            var input = h.Stage("mail_foto", s.Photo)[0];
            if (!Inspect.Contains(input, Samples.Marker)) ctx.Warn("Testaufbau: Testfoto ohne Testmetadaten");
            var r = await Run(ProcessAction.EmailCompress, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Note($"{Inspect.Mb(Inspect.Size(input))} → {Inspect.Mb(Inspect.Size(output))}");
            ctx.Check(!Inspect.Contains(output, Samples.Marker), "Kamera-/GPS-/Autor-Daten sind noch in der Datei");
            var (w, hgt) = Inspect.DisplaySize(output);
            ctx.Check(hgt > w, $"Foto wird quer statt hochkant angezeigt ({w}×{hgt})");
            ctx.Check(Ratio(Inspect.Size(output), Inspect.Size(input)) <= 0.85,
                "Foto wurde nicht spürbar kleiner (Komprimierung greift erst über dem Limit)");
        });

        h.Job(A, "12 Fotos (~55 MB) → ZIP unter 17 MB", async ctx =>
        {
            var inputs = h.Stage("mail_12fotos", s.Photos.ToArray());
            long before = inputs.Sum(Inspect.Size);
            var r = await Run(ProcessAction.EmailCompress, inputs);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Check(output.EndsWith(".zip", StringComparison.OrdinalIgnoreCase), "Kein ZIP bei mehr als 10 Dateien");
            ctx.Note($"{Inspect.Mb(before)} → {Inspect.Mb(Inspect.Size(output))}");
            ctx.Check(Inspect.Size(output) <= limit, "ZIP ist größer als 17 MB");
            var entries = Inspect.ZipEntries(output);
            ctx.Check(entries.Count == 12, $"12 Bilder im ZIP erwartet, gefunden: {entries.Count}");
        });

        h.Job(A, "Ordner „Urlaub“ (Fotos, Word, Text)", async ctx =>
        {
            var input = h.Stage("mail_ordner", s.Folder)[0];
            var r = await Run(ProcessAction.EmailCompress, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Check(output.EndsWith(".zip", StringComparison.OrdinalIgnoreCase), "Ordner wurde nicht als ZIP geliefert");
            ctx.Check(Inspect.Size(output) <= limit, "ZIP ist größer als 17 MB");
            var entries = Inspect.ZipEntries(output);
            ctx.Note(string.Join(", ", entries));
            ctx.Check(entries.Count == 6, $"6 Dateien erwartet, gefunden: {entries.Count}");
            ctx.Check(entries.Any(e => e.Contains("Tag 2/")), "Unterordner ging verloren");
        });

        h.Job(A, "ZIP-Datei mit Fotos", async ctx =>
        {
            var input = h.Stage("mail_zip", s.Zip)[0];
            var r = await Run(ProcessAction.EmailCompress, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Check(Inspect.Size(output) <= limit, "Ergebnis größer als 17 MB");
            ctx.Check(Inspect.Size(output) < Inspect.Size(input), "ZIP wurde nicht kleiner");
            ctx.Check(Inspect.ZipEntries(output).Count == 6, "Inhalt des ZIPs unvollständig");
        });

        h.Job(A, "Scan-PDF 6 Seiten", async ctx =>
        {
            var input = h.Stage("mail_scanpdf", s.ScanPdf)[0];
            var r = await Run(ProcessAction.EmailCompress, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Note($"{Inspect.Mb(Inspect.Size(input))} → {Inspect.Mb(Inspect.Size(output))}");
            ctx.Check(Inspect.Size(output) <= limit, "PDF ist größer als 17 MB");
            ctx.Check(await Inspect.PdfPages(output) == 6, "Seitenzahl stimmt nicht");
            ctx.Check(Ratio(Inspect.Size(output), Inspect.Size(input)) <= 0.85, "PDF wurde nicht spürbar kleiner");
        });

        h.Job(A, "PDF mit Text und Bild", async ctx =>
        {
            var input = h.Stage("mail_textpdf", s.TextPdf)[0];
            var r = await Run(ProcessAction.EmailCompress, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Note($"{Inspect.Mb(Inspect.Size(input))} → {Inspect.Mb(Inspect.Size(output))}");
            ctx.Check(await Inspect.PdfPages(output) == 2, "Seitenzahl stimmt nicht");
            ctx.Check(Ratio(Inspect.Size(output), Inspect.Size(input)) <= 0.85, "PDF wurde nicht spürbar kleiner");
        });

        h.Job(A, "Word-Datei mit 2 Fotos", async ctx =>
        {
            var input = h.Stage("mail_word", s.Docx)[0];
            var r = await Run(ProcessAction.EmailCompress, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Note($"{Inspect.Mb(Inspect.Size(input))} → {Inspect.Mb(Inspect.Size(output))}");
            ctx.Check(output.EndsWith(".docx", StringComparison.OrdinalIgnoreCase), "Ergebnis ist keine .docx");
            ctx.Check(Inspect.ZipEntries(output).Contains("word/document.xml"), "Dokument beschädigt");
            ctx.Check(Ratio(Inspect.Size(output), Inspect.Size(input)) <= 0.85, "Word-Datei wurde nicht spürbar kleiner");
        });

        h.Job(A, "Kleines Bild (100 KB)", async ctx =>
        {
            var input = h.Stage("mail_klein", s.Small)[0];
            var r = await Run(ProcessAction.EmailCompress, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            Inspect.Image(output);
        });

        h.Job(A, "PNG-Bildschirmfoto", async ctx =>
        {
            var input = h.Stage("mail_screenshot", s.Screenshot)[0];
            var r = await Run(ProcessAction.EmailCompress, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            Inspect.Image(output);
            ctx.Note($"{Path.GetFileName(output)}: {Inspect.Mb(Inspect.Size(input))} → {Inspect.Mb(Inspect.Size(output))}");
        });

        h.Job(A, "PNG mit Transparenz", async ctx =>
        {
            var input = h.Stage("mail_logo", s.Logo)[0];
            var r = await Run(ProcessAction.EmailCompress, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Check(output.EndsWith(".png", StringComparison.OrdinalIgnoreCase), "Transparenz ging verloren (kein PNG mehr)");
            Inspect.Image(output);
        });

        h.Job(A, "TIFF und BMP → JPEG", async ctx =>
        {
            var inputs = h.Stage("mail_tiffbmp", s.Tiff, s.Bmp);
            var r = await Run(ProcessAction.EmailCompress, inputs);
            ctx.Note(Inspect.Describe(r));
            ctx.Check(r.Outputs.Count == 2, $"2 Dateien erwartet, erhalten: {r.Outputs.Count}");
            foreach (var o in r.Outputs)
            {
                ctx.Check(o.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase), Path.GetFileName(o) + " ist kein JPEG");
                Inspect.Image(o);
            }
        });

        h.Job(A, "Große CSV-Tabelle (25 MB)", async ctx =>
        {
            var input = h.Stage("mail_csv", s.Csv)[0];
            var r = await Run(ProcessAction.EmailCompress, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Note($"{Path.GetFileName(output)} {Inspect.Mb(Inspect.Size(output))}");
            ctx.Check(Inspect.Size(output) <= limit, "Tabelle bleibt über 17 MB (wird nicht gepackt)");
        });

        h.Job(A, "Video 30 s Full HD, hochkant (MOV)", async ctx =>
        {
            var input = h.Stage("mail_video", Need(ctx, s.VideoRotated))[0];
            var source = await Inspect.Video(input);
            var r = await Run(ProcessAction.EmailCompress, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            var info = await Inspect.Video(output);
            ctx.Note($"{Inspect.Mb(Inspect.Size(input))} → {Inspect.Mb(Inspect.Size(output))}, {info.Width}×{info.Height}, Drehung {info.Rotation}° (Quelle {source.Rotation}°), {info.FrameRate:0} fps, Ton: {(info.HasAudio ? "ja" : "nein")}");
            ctx.Check(Inspect.Size(output) <= limit, "Video ist größer als 17 MB");
            ctx.Check(Math.Abs(info.Duration.TotalSeconds - source.Duration.TotalSeconds) < 1.5, "Videolänge stimmt nicht");
            ctx.Check(info.HasAudio, "Tonspur fehlt");
            if (source.Rotation != 0) ctx.Check(info.Rotation == source.Rotation, "Hochkant-Information ging verloren");
        });

        h.Job(A, "Kurzes Video mit hoher Bitrate (passt schon)", async ctx =>
        {
            var input = h.Stage("mail_video_kurz", Need(ctx, s.VideoShort))[0];
            var r = await Run(ProcessAction.EmailCompress, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Note($"{Inspect.Mb(Inspect.Size(input))} → {Inspect.Mb(Inspect.Size(output))}");
            await Inspect.Video(output);
            ctx.Check(Ratio(Inspect.Size(output), Inspect.Size(input)) <= 0.85, "Video wurde nicht spürbar kleiner");
        });

        h.Job(A, "Video 60 fps ohne Ton, Ziel 3 MB", async ctx =>
        {
            var input = h.Stage("mail_video60", Need(ctx, s.Video60))[0];
            var r = await Email(3, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            var info = await Inspect.Video(output);
            ctx.Note($"{Inspect.Mb(Inspect.Size(input))} → {Inspect.Mb(Inspect.Size(output))}, {info.FrameRate:0} fps");
            ctx.Check(Inspect.Size(output) <= 3 * Mb, "Größer als 3 MB");
            ctx.Check(!info.HasAudio, "Unerwartete Tonspur");
        });

        h.Job(A, "Video 30 s mit Ton, knappes Ziel 2 MB", async ctx =>
        {
            var input = h.Stage("mail_video_knapp", Need(ctx, s.VideoRotated))[0];
            var r = await Email(2, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            var info = await Inspect.Video(output);
            ctx.Note($"{Inspect.Mb(Inspect.Size(output))}, {info.Width}×{info.Height}");
            ctx.Check(Inspect.Size(output) <= 2 * Mb, "Größer als 2 MB");
            ctx.Check(info.HasAudio, "Tonspur fehlt");
        });

        h.Job(A, "Gemischt: Foto, PDF, Word, Video", async ctx =>
        {
            var sources = new List<string> { s.Photo, s.ScanPdf, s.Docx };
            if (s.VideoRotated != null) sources.Add(s.VideoRotated);
            var inputs = h.Stage("mail_gemischt", sources.ToArray());
            var r = await Run(ProcessAction.EmailCompress, inputs);
            ctx.Note(Inspect.Describe(r));
            long total = r.Outputs.Sum(Inspect.Size);
            ctx.Note($"{Inspect.Mb(inputs.Sum(Inspect.Size))} → {Inspect.Mb(total)} in {r.Outputs.Count} Datei(en)");
            ctx.Check(r.Outputs.Count == inputs.Length, $"{inputs.Length} Dateien erwartet, erhalten: {r.Outputs.Count}");
            ctx.Check(total <= limit, "Zusammen größer als 17 MB");
        });
    }

    // ---- Extra klein -----------------------------------------------------------------------------

    static void SmallCases(Harness h, SampleSet s)
    {
        const string A = "Extra klein (6 MB)";
        long limit = (long)(6 * Mb);

        h.Job(A, "Handyfoto 12 MP", async ctx =>
        {
            var input = h.Stage("klein_foto", s.Photo)[0];
            var r = await Run(ProcessAction.EmailCompressSmall, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            var (w, hgt) = Inspect.DisplaySize(output);
            ctx.Note($"{Inspect.Mb(Inspect.Size(input))} → {Inspect.Mb(Inspect.Size(output))}, {w}×{hgt}");
            ctx.Check(Inspect.Size(output) <= limit, "Größer als 6 MB");
            ctx.Check(Math.Max(w, hgt) <= 2048, "„Extra klein“ verkleinert das Foto nicht");
            ctx.Check(hgt > w, "Foto wird quer statt hochkant angezeigt");
        });

        h.Job(A, "12 Fotos", async ctx =>
        {
            var inputs = h.Stage("klein_12fotos", s.Photos.ToArray());
            var r = await Run(ProcessAction.EmailCompressSmall, inputs);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Check(Inspect.Size(output) <= limit, "ZIP größer als 6 MB");
            ctx.Check(Inspect.ZipEntries(output).Count == 12, "Nicht alle Fotos im ZIP");
        });

        h.Job(A, "Scan-PDF 6 Seiten", async ctx =>
        {
            var input = h.Stage("klein_scanpdf", s.ScanPdf)[0];
            var r = await Run(ProcessAction.EmailCompressSmall, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Note($"{Inspect.Mb(Inspect.Size(input))} → {Inspect.Mb(Inspect.Size(output))}");
            ctx.Check(Inspect.Size(output) <= limit, "PDF größer als 6 MB");
            ctx.Check(await Inspect.PdfPages(output) == 6, "Seitenzahl stimmt nicht");
        });

        h.Job(A, "Video 30 s Full HD", async ctx =>
        {
            var input = h.Stage("klein_video", Need(ctx, s.VideoRotated))[0];
            var r = await Run(ProcessAction.EmailCompressSmall, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            var info = await Inspect.Video(output);
            ctx.Note($"{Inspect.Mb(Inspect.Size(output))}, {info.Width}×{info.Height}");
            ctx.Check(Inspect.Size(output) <= limit, "Video größer als 6 MB");
        });
    }

    // ---- JPEG / PNG ------------------------------------------------------------------------------

    static void ConvertCases(Harness h, SampleSet s)
    {
        const string J = "In JPEG umwandeln";
        const string P = "In PNG umwandeln";

        h.Job(J, "PNG mit Transparenz", async ctx =>
        {
            var input = h.Stage("jpeg_logo", s.Logo)[0];
            var r = await Run(ProcessAction.ConvertJpeg, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Check(output.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase), "Kein JPEG");
            Inspect.Image(output);
        });

        h.Job(J, "TIFF", async ctx =>
        {
            var input = h.Stage("jpeg_tiff", s.Tiff)[0];
            var r = await Run(ProcessAction.ConvertJpeg, input);
            var output = Inspect.Single(ctx, r);
            ctx.Check(output.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase), "Kein JPEG");
            ctx.Note($"{Inspect.Mb(Inspect.Size(input))} → {Inspect.Mb(Inspect.Size(output))}");
        });

        h.Job(J, "PDF → ein Bild pro Seite", async ctx =>
        {
            var input = h.Stage("jpeg_pdf", s.TextPdf)[0];
            var r = await Run(ProcessAction.ConvertJpeg, input);
            ctx.Note(Inspect.Describe(r));
            ctx.Check(r.Outputs.Count == 2, $"2 Seitenbilder erwartet, erhalten: {r.Outputs.Count}");
            foreach (var o in r.Outputs) Inspect.Image(o);
        });

        h.Job(J, "Word-Datei (ohne Office)", async ctx =>
        {
            var input = h.Stage("jpeg_word", s.Docx)[0];
            try
            {
                var r = await Run(ProcessAction.ConvertJpeg, input);
                ctx.Note(Inspect.Describe(r));
                var output = Inspect.Single(ctx, r);
                Inspect.Image(output);
                if (r.Warnings.Count > 0) ctx.Warn("Ohne Office nur Vorschaubild");
            }
            catch (UserFacingException ex)
            {
                ctx.Warn("Ohne Office nicht möglich: " + ex.Message);
            }
        });

        h.Job(J, "Video → Vorschaubild", async ctx =>
        {
            var input = h.Stage("jpeg_video", Need(ctx, s.VideoShort))[0];
            try
            {
                var r = await Run(ProcessAction.ConvertJpeg, input);
                var output = Inspect.Single(ctx, r);
                Inspect.Image(output);
                ctx.Note(Inspect.Describe(r));
            }
            catch (UserFacingException ex)
            {
                ctx.Warn("Kein Vorschaubild: " + ex.Message);
            }
        });

        h.Job(P, "JPEG hochkant", async ctx =>
        {
            var input = h.Stage("png_foto", s.Photo)[0];
            var r = await Run(ProcessAction.ConvertPng, input);
            var output = Inspect.Single(ctx, r);
            ctx.Check(output.EndsWith(".png", StringComparison.OrdinalIgnoreCase), "Kein PNG");
            var (w, hgt) = Inspect.DisplaySize(output);
            ctx.Check(hgt > w, "Drehung ging verloren");
            ctx.Note($"{w}×{hgt}, {Inspect.Mb(Inspect.Size(output))}");
        });

        h.Job(P, "PDF → ein Bild pro Seite", async ctx =>
        {
            var input = h.Stage("png_pdf", s.TextPdf)[0];
            var r = await Run(ProcessAction.ConvertPng, input);
            ctx.Check(r.Outputs.Count == 2, $"2 Seitenbilder erwartet, erhalten: {r.Outputs.Count}");
            foreach (var o in r.Outputs) ctx.Check(o.EndsWith(".png", StringComparison.OrdinalIgnoreCase), "Kein PNG");
        });
    }

    // ---- PDF -------------------------------------------------------------------------------------

    static void ToPdfCases(Harness h, SampleSet s)
    {
        const string A = "Alles zu einer PDF";

        h.Job(A, "3 Bilder + 2 PDFs", async ctx =>
        {
            var inputs = h.Stage("pdf_mix", s.Photo, s.Screenshot, s.Logo, s.TextPdf, s.ScanPdf);
            var r = await Run(ProcessAction.ImagesToPdf, inputs);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            int pages = await Inspect.PdfPages(output);
            ctx.Note($"{pages} Seiten, {Inspect.Mb(Inspect.Size(output))}");
            ctx.Check(pages == 11, $"11 Seiten erwartet (3 + 2 + 6), erhalten: {pages}");
        });

        h.Job(A, "Word-Datei (ohne Office)", async ctx =>
        {
            var input = h.Stage("pdf_word", s.Docx)[0];
            try
            {
                var r = await Run(ProcessAction.ImagesToPdf, input);
                ctx.Note(Inspect.Describe(r));
                var output = Inspect.Single(ctx, r);
                ctx.Check(await Inspect.PdfPages(output) >= 1, "Leere PDF");
                if (r.Warnings.Count > 0) ctx.Warn("Ohne Office nur Vorschaubild");
            }
            catch (UserFacingException ex)
            {
                ctx.Warn("Ohne Office nicht möglich: " + ex.Message);
            }
        });
    }

    // ---- Metadaten -------------------------------------------------------------------------------

    static void MetadataCases(Harness h, SampleSet s)
    {
        const string A = "Metadaten entfernen";

        h.Job(A, "JPEG: GPS, Kamera, Autor", async ctx =>
        {
            var input = h.Stage("meta_jpeg", s.Photo)[0];
            var r = await Run(ProcessAction.StripMetadata, input);
            var output = Inspect.Single(ctx, r);
            ctx.Check(!Inspect.Contains(output, Samples.Marker), "Metadaten noch vorhanden");
            var (w, hgt) = Inspect.DisplaySize(output);
            ctx.Check(hgt > w, "Drehung ging verloren");
            ctx.Check(Ratio(Inspect.Size(output), Inspect.Size(input)) > 0.97, "Bild wurde neu komprimiert (sollte verlustfrei sein)");
            ctx.Note($"{Inspect.Mb(Inspect.Size(input))} → {Inspect.Mb(Inspect.Size(output))}");
        });

        h.Job(A, "PNG-Textfelder", async ctx =>
        {
            var input = h.Stage("meta_png", s.Screenshot)[0];
            ctx.Check(Inspect.Contains(input, Samples.Marker), "Testaufbau: Marker fehlt im PNG");
            var r = await Run(ProcessAction.StripMetadata, input);
            var output = Inspect.Single(ctx, r);
            ctx.Check(!Inspect.Contains(output, Samples.Marker), "Textfelder noch vorhanden");
        });

        h.Job(A, "PDF: Autor und Ersteller", async ctx =>
        {
            var input = h.Stage("meta_pdf", s.TextPdf)[0];
            var r = await Run(ProcessAction.StripMetadata, input);
            var output = Inspect.Single(ctx, r);
            ctx.Note("Autor danach: " + (Inspect.PdfAuthor(output) ?? "(leer)"));
            ctx.Check(!Inspect.Contains(output, Samples.Marker), "Autor/Ersteller noch in der PDF");
            ctx.Check(await Inspect.PdfPages(output) == 2, "Seiten fehlen");
        });

        h.Job(A, "Word: Autor und Firma", async ctx =>
        {
            var input = h.Stage("meta_word", s.Docx)[0];
            var r = await Run(ProcessAction.StripMetadata, input);
            var output = Inspect.Single(ctx, r);
            ctx.Check(!Inspect.Contains(Inspect.ZipEntry(output, "docProps/core.xml"), Samples.Marker), "Autor noch vorhanden");
            ctx.Check(!Inspect.Contains(Inspect.ZipEntry(output, "docProps/app.xml"), Samples.Marker), "Firma noch vorhanden");
        });
    }

    // ---- Schwärzen -------------------------------------------------------------------------------

    static int Boxes(JobResult r)
    {
        var digits = new string(r.Title.TakeWhile(char.IsDigit).ToArray());
        return int.TryParse(digits, out var n) ? n : 0;
    }

    static async Task<JobResult> RedactOrSkip(Ctx ctx, ProcessAction action, string input)
    {
        try
        {
            return await Run(action, input);
        }
        catch (UserFacingException ex) when (ex.Message.Contains("OCR", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Skip("Keine Texterkennungs-Sprache auf dem Testrechner: " + ex.Message);
            throw;
        }
    }

    static void RedactCases(Harness h, SampleSet s)
    {
        const string A = "Schwärzen";

        h.Job(A, "Sensibles im Bild", async ctx =>
        {
            var input = h.Stage("schwaerzen_bild", s.Sensitive)[0];
            var r = await RedactOrSkip(ctx, ProcessAction.RedactSensitive, input);
            ctx.Note(Inspect.Describe(r));
            Inspect.Single(ctx, r);
            ctx.Check(Boxes(r) >= 3, $"E-Mail, IBAN und Telefon erwartet (≥ 3 Stellen), gefunden: {Boxes(r)}");
        });

        h.Job(A, "Sensibles in PDF", async ctx =>
        {
            var input = h.Stage("schwaerzen_pdf", s.TextPdf)[0];
            var r = await RedactOrSkip(ctx, ProcessAction.RedactSensitive, input);
            ctx.Note(Inspect.Describe(r));
            var output = Inspect.Single(ctx, r);
            ctx.Check(Boxes(r) >= 3, $"≥ 3 Stellen erwartet, gefunden: {Boxes(r)}");
            ctx.Check(await Inspect.PdfPages(output) == 2, "Seiten fehlen");
            ctx.Check(!Inspect.Contains(output, "max.mustermann"), "Originaltext steckt noch in der PDF");
        });

        h.Job(A, "Alles schwärzen (Bild)", async ctx =>
        {
            var input = h.Stage("schwaerzen_alles", s.Sensitive)[0];
            var r = await RedactOrSkip(ctx, ProcessAction.RedactAllText, input);
            ctx.Note(Inspect.Describe(r));
            Inspect.Single(ctx, r);
            ctx.Check(Boxes(r) >= 10, $"Alle Wörter erwartet (≥ 10), gefunden: {Boxes(r)}");
        });
    }

    // ---- ZIP -------------------------------------------------------------------------------------

    static void ZipCases(Harness h, SampleSet s)
    {
        const string A = "Als ZIP packen";

        h.Job(A, "Ordner", async ctx =>
        {
            var input = h.Stage("zip_ordner", s.Folder)[0];
            var r = await Run(ProcessAction.ZipOnly, input);
            var output = Inspect.Single(ctx, r);
            var entries = Inspect.ZipEntries(output);
            ctx.Note(string.Join(", ", entries));
            ctx.Check(entries.Count == 6, $"6 Dateien erwartet, gefunden: {entries.Count}");
        });

        h.Job(A, "Zwei Dateien", async ctx =>
        {
            var inputs = h.Stage("zip_dateien", s.Photo, s.TextPdf);
            var r = await Run(ProcessAction.ZipOnly, inputs);
            var output = Inspect.Single(ctx, r);
            ctx.Check(Inspect.ZipEntries(output).Count == 2, "2 Dateien im ZIP erwartet");
        });
    }

    // ---- Oberfläche & System ---------------------------------------------------------------------

    static void UiCases(Harness h, SampleSet s, string pictures)
    {
        const string A = "Oberfläche & System";

        h.Ui(A, "Zitrone mit Liquid Glass zeichnen", ctx =>
        {
            var settings = SettingsStore.Current;
            var view = new CitrusView();
            var segments = settings.Segments.Select(a =>
            {
                var info = ActionCatalog.Get(a);
                return new CitrusView.Segment(a, info.Glyph, info.ShortLabel, info.Title, ActionCatalog.Describe(a, settings), true);
            }).ToList();
            view.Configure(segments, settings.Variety, settings.ShowLabels, ActionCatalog.Get(settings.CenterAction).Title,
                "hier loslassen – oder auf ein Stück ziehen");

            const int size = 430;
            var backdropImage = LiquidGlass.CreateSampleBackdrop(size, 1.0);
            var grid = new Grid { Width = size, Height = size };
            grid.Children.Add(new Image { Source = backdropImage, Stretch = Stretch.Fill });
            grid.Children.Add(view);
            grid.Measure(new Size(size, size));
            grid.Arrange(new Rect(0, 0, size, size));
            grid.UpdateLayout();

            var backdrop = LiquidGlass.FromBitmap(backdropImage);
            var watch = Stopwatch.StartNew();
            var glass = LiquidGlass.Render(backdrop, view.ShapeFor(backdrop.Width, backdrop.Height), CitrusView.GlassParameters(settings));
            watch.Stop();
            view.SetGlass(glass);
            view.SetGlass(glass); // second call skips the fade-in, so the snapshot shows the finished glass
            grid.UpdateLayout();

            var snapshot = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            snapshot.Render(grid);
            snapshot.Freeze();
            Samples.WritePng(Path.Combine(pictures, "zitrone.png"), snapshot);
            ctx.Note($"Glas in {watch.ElapsedMilliseconds} ms berechnet, Bild: bilder/zitrone.png");

            // Same fruit while a file hovers over "E-Mail": the middle explains the function.
            view.Hover = 0;
            grid.UpdateLayout();
            var hover = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            hover.Render(grid);
            hover.Freeze();
            Samples.WritePng(Path.Combine(pictures, "zitrone_hover.png"), hover);
            view.Hover = CitrusView.None;

            ctx.Check(view.HitTest(new Point(size / 2.0, size / 2.0)) == CitrusView.CenterHit, "Mitte wird nicht erkannt");
            int top = view.HitTest(new Point(size / 2.0, size * 0.22));
            ctx.Check(top == 0, $"Oberstes Stück nicht erkannt (Treffer {top})");
            ctx.Check(view.HitTest(new Point(2, 2)) == CitrusView.None, "Ecke außerhalb zählt als Treffer");
            if (watch.ElapsedMilliseconds > 1500) ctx.Warn("Glasberechnung langsam");
        });

        h.Ui(A, "Ziehen & Ablegen: normale Dateien", ctx =>
        {
            var paths = new[] { s.Photo, s.TextPdf };
            var data = new DataObject(DataFormats.FileDrop, paths);
            ctx.Check(DropData.HasFiles(data), "Dateien im Drag-Objekt nicht erkannt");
            var files = DropData.ExtractFiles(data);
            ctx.Check(files.SequenceEqual(paths), "Falsche Pfade: " + string.Join(", ", files));
        });

        h.Ui(A, "Ziehen & Ablegen: Anhang aus Outlook (virtuell)", ctx =>
        {
            var payload = File.ReadAllBytes(s.TextPdf);
            var descriptor = new byte[4 + 592];
            BitConverter.GetBytes(1).CopyTo(descriptor, 0);
            BitConverter.GetBytes(0x40u).CopyTo(descriptor, 4); // FD_FILESIZE
            BitConverter.GetBytes((uint)payload.Length).CopyTo(descriptor, 4 + 68);
            Encoding.Unicode.GetBytes("Anhang aus Outlook.pdf").CopyTo(descriptor, 4 + 72);

            var data = new DataObject();
            data.SetData("FileGroupDescriptorW", new MemoryStream(descriptor));
            data.SetData("FileContents", new MemoryStream(payload));
            ctx.Check(DropData.HasFiles(data), "Virtuelle Datei nicht erkannt");
            var files = DropData.ExtractFiles(data);
            if (files.Length == 0)
            {
                ctx.Warn("Nachbau eines Outlook-Anhangs ließ sich nicht auslesen (WPF-Testobjekt verhält sich anders als Outlook)");
                return;
            }
            ctx.Check(Path.GetFileName(files[0]) == "Anhang aus Outlook.pdf", "Dateiname falsch: " + files[0]);
            ctx.Check(File.ReadAllBytes(files[0]).AsSpan().SequenceEqual(payload), "Inhalt beschädigt");
        });

        h.Ui(A, "Zwischenablage (Strg+V)", ctx =>
        {
            ctx.Check(ShellIntegration.CopyFilesToClipboard(new[] { s.Photo }), "Zwischenablage blockiert");
            var list = Clipboard.GetFileDropList();
            ctx.Check(list.Contains(s.Photo), "Datei nicht in der Zwischenablage");
        });

        h.Ui(A, "„Senden an“-Einträge", ctx =>
        {
            ShellIntegration.InstallSendTo();
            ctx.Check(ShellIntegration.SendToInstalled, "Verknüpfung wurde nicht angelegt");
            ShellIntegration.RemoveSendTo();
            ctx.Check(!ShellIntegration.SendToInstalled, "Verknüpfung wurde nicht entfernt");
        });

        h.Ui(A, "Einstellungen speichern und laden", ctx =>
        {
            double before = SettingsStore.Current.TargetMegabytes;
            SettingsStore.Update(x => x.TargetMegabytes = 12.5);
            SettingsStore.Load();
            ctx.Check(Math.Abs(SettingsStore.Current.TargetMegabytes - 12.5) < 0.001, "Wert ging beim Speichern verloren");
            SettingsStore.Update(x => x.TargetMegabytes = before);
            Program.ApplyTestSettings();
        });
    }
}
