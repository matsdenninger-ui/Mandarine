using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using Zytrus.Core;
using Zytrus.Processing;

namespace Zytrus.SelfTest;

internal enum Outcome { Ok, Hinweis, Fehler, Uebersprungen }

internal sealed record CaseResult(string Area, string Name, Outcome Outcome, string Details, TimeSpan Duration);

internal sealed class CheckFailed : Exception
{
    public CheckFailed(string message) : base(message) { }
}

internal sealed class SkipCase : Exception
{
    public SkipCase(string message) : base(message) { }
}

/// <summary>What a single test case can report besides pass/fail.</summary>
internal sealed class Ctx
{
    readonly List<string> _notes = new();
    public bool Warned { get; private set; }

    public void Note(string text) => _notes.Add(text);

    public void Warn(string text)
    {
        Warned = true;
        _notes.Add("⚠ " + text);
    }

    public void Check(bool condition, string message)
    {
        if (!condition) throw new CheckFailed(message);
    }

    public void Skip(string reason) => throw new SkipCase(reason);

    public string Text => string.Join(" · ", _notes);
}

internal sealed class NullProgress : IProgress<JobProgress>
{
    public string Last { get; private set; } = "";
    public void Report(JobProgress value) => Last = value.Message;
}

/// <summary>Runs cases, prints GitHub annotations, writes the Markdown report.</summary>
internal sealed class Harness
{
    readonly List<CaseResult> _results = new();
    readonly string _casesRoot;

    public Harness(string casesRoot)
    {
        _casesRoot = casesRoot;
        Directory.CreateDirectory(casesRoot);
    }

    public IReadOnlyList<CaseResult> Results => _results;

    /// <summary>Runs on the calling (STA) thread – for UI pieces.</summary>
    public void Ui(string area, string name, Action<Ctx> body) => Execute(area, name, ctx =>
    {
        body(ctx);
        return Task.CompletedTask;
    }, onWorker: false);

    /// <summary>Runs on a thread-pool thread, like the app runs its jobs.</summary>
    public void Job(string area, string name, Func<Ctx, Task> body) => Execute(area, name, body, onWorker: true);

    void Execute(string area, string name, Func<Ctx, Task> body, bool onWorker)
    {
        var ctx = new Ctx();
        var watch = Stopwatch.StartNew();
        Outcome outcome;
        string details;
        try
        {
            if (onWorker) Task.Run(() => body(ctx)).GetAwaiter().GetResult();
            else body(ctx).GetAwaiter().GetResult();
            outcome = ctx.Warned ? Outcome.Hinweis : Outcome.Ok;
            details = ctx.Text;
        }
        catch (SkipCase skip)
        {
            outcome = Outcome.Uebersprungen;
            details = Join(skip.Message, ctx.Text);
        }
        catch (CheckFailed fail)
        {
            outcome = Outcome.Fehler;
            details = Join(fail.Message, ctx.Text);
        }
        catch (Exception ex)
        {
            outcome = Outcome.Fehler;
            details = Join($"{ex.GetType().Name}: {ex.Message}", ctx.Text) + "\n" + ex.StackTrace;
        }
        watch.Stop();

        var result = new CaseResult(area, name, outcome, details, watch.Elapsed);
        _results.Add(result);

        string firstLine = details.Split('\n')[0];
        Console.WriteLine($"[{Label(outcome)}] {area} / {name} ({watch.Elapsed.TotalSeconds:0.0} s) {firstLine}");
        if (outcome == Outcome.Fehler) Console.WriteLine($"::error title={Escape(area + " / " + name)}::{Escape(firstLine)}");
        if (outcome == Outcome.Hinweis) Console.WriteLine($"::warning title={Escape(area + " / " + name)}::{Escape(firstLine)}");
    }

    static string Join(string a, string b) => string.IsNullOrEmpty(b) ? a : a + " · " + b;

    static string Escape(string s) => s.Replace("%", "%25").Replace("\r", "").Replace("\n", "%0A").Replace(":", "%3A").Replace(",", "%2C");

    public static string Label(Outcome o) => o switch
    {
        Outcome.Ok => "OK",
        Outcome.Hinweis => "HINWEIS",
        Outcome.Fehler => "FEHLER",
        _ => "ÜBERSPRUNGEN"
    };

    // ---- per-case working folders ----------------------------------------------------------------

    int _caseCounter;

    /// <summary>Copies sample files or folders into a fresh folder for one case; outputs land next to them.</summary>
    public string[] Stage(string slug, params string[] sources)
    {
        var folder = Path.Combine(_casesRoot, $"{++_caseCounter:00}_{slug}");
        Directory.CreateDirectory(folder);
        var staged = new List<string>();
        foreach (var source in sources)
        {
            var target = Path.Combine(folder, Path.GetFileName(source.TrimEnd('\\', '/')));
            if (Directory.Exists(source)) CopyDirectory(source, target);
            else File.Copy(source, target, true);
            staged.Add(target);
        }
        return staged.ToArray();
    }

    static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (var file in Directory.GetFiles(source)) File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
        foreach (var dir in Directory.GetDirectories(source)) CopyDirectory(dir, Path.Combine(target, Path.GetFileName(dir)));
    }

    // ---- report --------------------------------------------------------------------------------

    public void WriteReport(string path, string commit, IEnumerable<string> environment, IEnumerable<string> logTail)
    {
        int ok = _results.Count(r => r.Outcome == Outcome.Ok);
        int warn = _results.Count(r => r.Outcome == Outcome.Hinweis);
        int fail = _results.Count(r => r.Outcome == Outcome.Fehler);
        int skip = _results.Count(r => r.Outcome == Outcome.Uebersprungen);

        var sb = new StringBuilder();
        sb.AppendLine("# Zytrus – Selbsttest auf Windows");
        sb.AppendLine();
        sb.AppendLine($"Commit `{commit}` · {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
        sb.AppendLine();
        sb.AppendLine($"**{ok} OK · {warn} Hinweise · {fail} Fehler · {skip} übersprungen**");
        sb.AppendLine();
        sb.AppendLine("## Umgebung");
        foreach (var line in environment) sb.AppendLine("- " + line);
        sb.AppendLine();
        sb.AppendLine("## Ergebnisse");
        sb.AppendLine();
        sb.AppendLine("| Bereich | Test | Ergebnis | Dauer | Details |");
        sb.AppendLine("|---|---|---|---|---|");
        foreach (var r in _results)
        {
            var detail = r.Details.Split('\n')[0].Replace("|", "\\|");
            sb.AppendLine($"| {r.Area} | {r.Name} | {Label(r.Outcome)} | {r.Duration.TotalSeconds:0.0} s | {detail} |");
        }

        var withStack = _results.Where(r => r.Outcome == Outcome.Fehler && r.Details.Contains('\n')).ToList();
        if (withStack.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Fehlerdetails");
            foreach (var r in withStack)
            {
                sb.AppendLine($"### {r.Area} / {r.Name}");
                sb.AppendLine("```");
                sb.AppendLine(r.Details);
                sb.AppendLine("```");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Zytrus-Protokoll (Ende)");
        sb.AppendLine("```");
        foreach (var line in logTail) sb.AppendLine(line);
        sb.AppendLine("```");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        File.WriteAllText(Path.ChangeExtension(path, ".txt"), $"OK={ok} HINWEIS={warn} FEHLER={fail} SKIP={skip} COMMIT={commit}\n");
    }
}

/// <summary>Checks on produced files.</summary>
internal static class Inspect
{
    public static long Size(string path) => new FileInfo(path).Length;

    public static string Mb(long bytes) => Format.Size(bytes);

    public static (int Width, int Height, ushort Orientation) Image(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        return (frame.PixelWidth, frame.PixelHeight, ImageCodec.ReadOrientation(frame.Metadata as BitmapMetadata));
    }

    /// <summary>Size as a viewer shows it (EXIF orientation 5–8 swaps width and height).</summary>
    public static (int Width, int Height) DisplaySize(string path)
    {
        var (w, h, o) = Image(path);
        return o is >= 5 and <= 8 ? (h, w) : (w, h);
    }

    /// <summary>Marker as ASCII, UTF-16LE or UTF-16BE anywhere in the file.</summary>
    public static bool Contains(string path, string marker) => Contains(File.ReadAllBytes(path), marker);

    public static bool Contains(byte[] data, string marker) =>
        IndexOf(data, Encoding.ASCII.GetBytes(marker)) >= 0 ||
        IndexOf(data, Encoding.Unicode.GetBytes(marker)) >= 0 ||
        IndexOf(data, Encoding.BigEndianUnicode.GetBytes(marker)) >= 0;

    static int IndexOf(byte[] haystack, byte[] needle) => haystack.AsSpan().IndexOf(needle);

    public static List<string> ZipEntries(string path)
    {
        using var zip = ZipFile.OpenRead(path);
        return zip.Entries.Where(e => !e.FullName.EndsWith('/')).Select(e => e.FullName).ToList();
    }

    public static byte[] ZipEntry(string path, string name)
    {
        using var zip = ZipFile.OpenRead(path);
        var entry = zip.GetEntry(name) ?? throw new CheckFailed($"{Path.GetFileName(path)}: Eintrag {name} fehlt");
        using var s = entry.Open();
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        return ms.ToArray();
    }

    public static async Task<int> PdfPages(string path)
    {
        var doc = await PdfRasterizer.OpenAsync(path);
        return (int)doc.PageCount;
    }

    public static string? PdfAuthor(string path)
    {
        var doc = PdfSharp.Pdf.IO.PdfReader.Open(path, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import);
        return doc.Info.Author;
    }

    public static Task<VideoCompressor.VideoInfo> Video(string path) => VideoCompressor.ProbeAsync(path);

    public static string Describe(JobResult r) =>
        $"„{r.Title}“ {r.Detail}" + (r.Warnings.Count > 0 ? " · Warnungen: " + string.Join(" / ", r.Warnings) : "");

    public static string Single(Ctx ctx, JobResult r)
    {
        ctx.Check(r.Outputs.Count == 1, $"1 Ergebnisdatei erwartet, erhalten: {r.Outputs.Count}");
        var path = r.Outputs[0];
        ctx.Check(File.Exists(path), "Ergebnisdatei fehlt: " + path);
        ctx.Check(Size(path) > 0, "Ergebnisdatei ist leer");
        return path;
    }
}
