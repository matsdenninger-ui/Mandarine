using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Zytrus.Processing;

namespace Zytrus.Core;

/// <summary>How hard "compress" squeezes before the size limit even comes into play.</summary>
public enum CompressionStrength
{
    /// <summary>"Für E-Mail": visibly the same, clearly smaller (photos ≤ 3200 px, PDFs ~200 dpi, videos ≤ 6 Mbit/s).</summary>
    Normal,

    /// <summary>"Extra klein": good enough for a screen (photos ≤ 1600 px, PDFs ~120 dpi, videos ≤ 2 Mbit/s).</summary>
    Small
}

/// <summary>
/// "Compress for e-mail": every file is made smaller if that is possible without visible loss, and everything
/// together is guaranteed to fit under the mail limit.
///
///  1. Light pass – lossless metadata strip, exotic formats (HEIC, TIFF …) → JPEG/PNG.
///  2. First ladder step for images, PDFs and Office files – always, kept only if clearly smaller.
///     Further steps (gentle → aggressive) only while everything together is still over the limit.
///  3. Videos are capped at a sensible bitrate and get whatever budget is left, split by duration.
///     If they can't fit at a watchable bitrate, the other files are squeezed further first.
///  4. Well-compressible other files (tables, text, logs) are delivered zipped.
/// </summary>
internal sealed class EmailPipeline
{
    /// <summary>A first-step result must save at least this much, otherwise the original is kept.</summary>
    const double GentleGain = 0.90;

    /// <summary>PNG → JPEG costs sharpness on text and edges: only worth it when it saves a lot.</summary>
    const double FormatSwitchGain = 0.60;

    readonly AppSettings _settings = SettingsStore.Current;
    readonly string _workDir;
    readonly IProgress<JobProgress> _progress;
    readonly CancellationToken _ct;
    readonly JobResult _result = new();
    readonly ParallelOptions _parallel;
    readonly double _targetMegabytes;
    readonly CompressionStrength _strength;

    EmailPipeline(string workDir, double targetMegabytes, CompressionStrength strength, IProgress<JobProgress> progress, CancellationToken ct)
    {
        _workDir = workDir;
        _targetMegabytes = targetMegabytes;
        _strength = strength;
        _progress = progress;
        _ct = ct;
        _parallel = new ParallelOptions { CancellationToken = ct, MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
    }

    public static Task<JobResult> RunAsync(IReadOnlyList<string> paths, string workDir, double targetMegabytes, IProgress<JobProgress> progress, CancellationToken ct) =>
        RunAsync(paths, workDir, targetMegabytes, CompressionStrength.Normal, progress, ct);

    public static Task<JobResult> RunAsync(IReadOnlyList<string> paths, string workDir, double targetMegabytes, CompressionStrength strength,
        IProgress<JobProgress> progress, CancellationToken ct) =>
        new EmailPipeline(workDir, targetMegabytes, strength, progress, ct).RunAsync(paths);

    // ---- strength ------------------------------------------------------------------------------

    /// <summary>Ladder level the first step uses for a kind.</summary>
    int StartLevel(ItemKind kind) => _strength == CompressionStrength.Small
        ? kind switch { ItemKind.Image => 3, ItemKind.Pdf => 2, ItemKind.Office => 2, _ => 0 }
        : 0;

    /// <summary>Highest video bitrate (H.264, kbit/s) – more doesn't look better in a mail.</summary>
    double VideoCapKbps => _strength == CompressionStrength.Small ? 2000 : 6000;

    static int MaxLevelFor(ItemKind kind) => kind switch
    {
        ItemKind.Image => ImageCompressor.MaxLevel,
        ItemKind.Pdf => PdfCompressor.MaxLevel,
        ItemKind.Office => OfficeCompressor.MaxLevel,
        _ => 0
    };

    bool Exhausted(ItemKind kind, int step) => StartLevel(kind) + step >= MaxLevelFor(kind);

    // ---- pipeline ------------------------------------------------------------------------------

    async Task<JobResult> RunAsync(IReadOnlyList<string> paths)
    {
        _progress.Report(new JobProgress("Dateien werden analysiert …"));
        var set = InputExpander.Expand(paths, _workDir, expandZips: true);
        var items = set.Items;
        _result.BytesBefore = set.TotalSize;

        var best = new ProducedFile[items.Count];

        // Tables, text and logs shrink a lot in a zip – then the result is delivered as one.
        var zipWorthy = new HashSet<int>();
        for (int i = 0; i < items.Count; i++)
        {
            best[i] = Unchanged(items[i]);
            if (items[i].Kind != ItemKind.Other || items[i].Size < 256 * 1024 || FileKinds.IsAlreadyCompressed(items[i].SourcePath)) continue;
            long zipped = EstimateZipped(items[i].SourcePath);
            if (zipped < items[i].Size * 0.7)
            {
                zipWorthy.Add(i);
                best[i] = best[i] with { Size = zipped };
            }
        }

        bool forceZip = zipWorthy.Count > 0;
        bool willZip = forceZip || set.HasContainer || items.Count > _settings.ZipWhenMoreThan;
        long target = (long)(_targetMegabytes * 1024 * 1024);
        long budget = target - (willZip ? ZipBuilder.Overhead(items.Count) : 0);

        // ---- 1. light pass -------------------------------------------------------------------
        _progress.Report(new JobProgress("Metadaten werden entfernt …"));
        Parallel.For(0, items.Count, _parallel, i =>
        {
            var item = items[i];
            if (item.Kind == ItemKind.Image) best[i] = Safe(item, () => ImageCompressor.Light(item, _workDir, _settings.StripMetadata));
        });

        // ---- 2. ladder -----------------------------------------------------------------------
        var ladder = Enumerable.Range(0, items.Count).Where(i => items[i].Kind is ItemKind.Image or ItemKind.Pdf or ItemKind.Office).ToList();
        var videos = new List<(int Index, VideoCompressor.VideoInfo Info)>();
        foreach (var i in Enumerable.Range(0, items.Count).Where(i => items[i].Kind == ItemKind.Video))
        {
            try
            {
                videos.Add((i, await VideoCompressor.ProbeAsync(items[i].SourcePath)));
            }
            catch (Exception ex)
            {
                Log.Error("Video probe", ex);
                AddWarningOnce($"{items[i].RelativePath}: Video konnte nicht gelesen werden, unverändert übernommen.");
            }
        }
        var videoIndexes = videos.Select(v => v.Index).ToHashSet();
        long fixedSize = Enumerable.Range(0, items.Count)
            .Where(i => !ladder.Contains(i) && !videoIndexes.Contains(i))
            .Sum(i => best[i].Size);

        var frozen = new bool[items.Count]; // items that failed – stop retrying them
        int lastStep = ladder.Count == 0 ? 0 : ladder.Max(i => Math.Max(0, MaxLevelFor(items[i].Kind) - StartLevel(items[i].Kind)));

        for (int step = 0; step <= lastStep; step++)
        {
            _ct.ThrowIfCancellationRequested();
            if (ladder.Count > 0)
            {
                _progress.Report(new JobProgress(
                    step == 0 ? "Bilder & Dokumente werden verkleinert …" : $"Noch zu groß – stärkere Stufe {step + 1} …",
                    (double)step / (lastStep + 1)));
                await RunLadderStep(items, ladder, step, best, frozen);
            }

            long remaining = budget - fixedSize - ladder.Sum(i => best[i].Size);
            long videoFloor = videos.Sum(v => Math.Min(best[v.Index].Size, VideoCompressor.MinimumBytes(v.Info)));
            if (videos.Count == 0 ? remaining >= 0 : remaining >= videoFloor * 1.05) break;
            if (ladder.All(i => frozen[i] || Exhausted(items[i].Kind, step))) break; // nothing left to squeeze
        }

        // ---- 3. videos -----------------------------------------------------------------------
        if (videos.Count > 0)
        {
            long left = budget - fixedSize - ladder.Sum(i => best[i].Size);
            long floor = videos.Sum(v => Math.Min(best[v.Index].Size, VideoCompressor.MinimumBytes(v.Info)));
            if (videos.Sum(v => best[v.Index].Size) > left && left < floor * 1.05)
            {
                long needed = floor + fixedSize + ladder.Sum(i => best[i].Size);
                throw new UserFacingException(
                    $"Passt nicht unter {Format.Megabytes(_targetMegabytes)}: allein die Videos brauchen mindestens " +
                    $"{Format.Size(needed)}. Tipp: Videos kürzen, aufteilen oder per Link teilen.");
            }
            await TranscodeVideos(items, videos, Math.Max(0, left), best);
        }

        return Finish(set, best, target, forceZip);
    }

    async Task RunLadderStep(List<InputItem> items, List<int> ladder, int step, ProducedFile[] best, bool[] frozen)
    {
        bool Due(int i) => !frozen[i] && StartLevel(items[i].Kind) + step <= MaxLevelFor(items[i].Kind);

        var images = ladder.Where(i => items[i].Kind == ItemKind.Image && Due(i)).ToList();
        Parallel.ForEach(images, _parallel, i =>
        {
            try
            {
                Keep(best, i, ImageCompressor.AtLevel(items[i], StartLevel(ItemKind.Image) + step, _workDir), step);
            }
            catch (Exception ex)
            {
                Freeze(items[i], ex, frozen, i);
            }
        });

        foreach (var i in ladder.Where(i => items[i].Kind is ItemKind.Pdf or ItemKind.Office && Due(i)))
        {
            _ct.ThrowIfCancellationRequested();
            var item = items[i];
            int level = StartLevel(item.Kind) + step;
            // A PDF that is already small doesn't need to be rasterized.
            if (item.Kind == ItemKind.Pdf && PdfCompressor.IsRasterLevel(level) && best[i].Changed && best[i].Size < 1_000_000) continue;
            try
            {
                var produced = item.Kind == ItemKind.Pdf
                    ? await PdfCompressor.AtLevelAsync(item, level, _workDir, _settings.StripMetadata, _ct)
                    : OfficeCompressor.AtLevel(item, level, _workDir, _settings.StripMetadata);
                bool kept = Keep(best, i, produced, step);
                if (kept && item.Kind == ItemKind.Pdf && PdfCompressor.IsRasterLevel(level))
                    AddWarningOnce($"{item.RelativePath}: als Bild-PDF gespeichert (Text nicht mehr markierbar).");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Freeze(item, ex, frozen, i);
            }
        }
    }

    /// <summary>
    /// Every video gets at most its quality cap and at most its share of the budget (by duration).
    /// Videos that are already below both stay untouched.
    /// </summary>
    async Task TranscodeVideos(List<InputItem> items, List<(int Index, VideoCompressor.VideoInfo Info)> videos, long budget, ProducedFile[] best)
    {
        static double Seconds(VideoCompressor.VideoInfo info) => Math.Max(1, info.Duration.TotalSeconds);

        var plan = new Dictionary<int, long>();
        var pending = videos.ToList();
        long available = budget;
        bool changed = true;
        while (changed && pending.Count > 0)
        {
            changed = false;
            double totalSeconds = pending.Sum(v => Seconds(v.Info));
            foreach (var v in pending.ToList())
            {
                long share = (long)(available * Seconds(v.Info) / totalSeconds);
                long wanted = Math.Min(best[v.Index].Size, VideoCompressor.CapBytes(v.Info, VideoCapKbps));
                if (wanted <= share)
                {
                    plan[v.Index] = wanted;
                    available -= wanted;
                    pending.Remove(v);
                    changed = true;
                }
            }
        }
        double secondsLeft = pending.Sum(v => Seconds(v.Info));
        foreach (var v in pending) plan[v.Index] = (long)(available * Seconds(v.Info) / secondsLeft);

        // Re-encoding costs time and a little quality: only when it saves at least 10 %.
        var work = videos.Where(v => plan[v.Index] < best[v.Index].Size * 0.9).ToList();
        int done = 0;
        foreach (var (index, info) in work)
        {
            _ct.ThrowIfCancellationRequested();
            var item = items[index];
            long targetBytes = plan[index];
            var output = WorkFiles.Path(_workDir, item, "video", ".mp4");
            int position = done;
            var progress = new Progress<double>(p => _progress.Report(new JobProgress(
                $"Video {position + 1}/{work.Count} wird verkleinert … {p:P0}", (position + p) / work.Count)));

            long size;
            try
            {
                size = await VideoCompressor.TranscodeAsync(item.SourcePath, output, info, targetBytes, VideoCapKbps, _settings.PreferHevc, progress, _ct);
                if (size > targetBytes * 1.04)
                {
                    // Encoder overshot (common for very short or very static clips): one corrective pass.
                    long corrected = (long)(targetBytes * (double)targetBytes / size * 0.97);
                    size = await VideoCompressor.TranscodeAsync(item.SourcePath, output, info, corrected, VideoCapKbps, _settings.PreferHevc, progress, _ct);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException && pending.All(p => p.Index != index))
            {
                // Only the optional quality cap failed (e.g. missing codec) – the video fits its share as it is.
                Log.Error("Video cap " + item.SourcePath, ex);
                AddWarningOnce($"{item.RelativePath}: Video konnte nicht verkleinert werden, Original verwendet.");
                done++;
                continue;
            }

            if (size < best[index].Size)
                best[index] = new ProducedFile(item, output, WorkFiles.WithExtension(item.RelativePath, ".mp4"), size, true);
            done++;
        }
    }

    // ---- helpers -------------------------------------------------------------------------------

    /// <summary>
    /// Keeps the smaller file. On the first step a result must be clearly smaller (and much smaller when it
    /// turns a PNG into a JPEG), so files that are already well compressed are not re-encoded for nothing.
    /// </summary>
    static bool Keep(ProducedFile[] best, int i, ProducedFile candidate, int step)
    {
        lock (best)
        {
            double factor = 1.0;
            if (step == 0)
            {
                bool formatSwitch = !string.Equals(Path.GetExtension(candidate.RelativePath), Path.GetExtension(best[i].RelativePath), StringComparison.OrdinalIgnoreCase);
                factor = formatSwitch ? FormatSwitchGain : GentleGain;
            }
            if (candidate.Size >= best[i].Size * factor) return false;
            best[i] = candidate;
            return true;
        }
    }

    /// <summary>Size after Deflate (fast setting – the real zip uses the smallest one).</summary>
    static long EstimateZipped(string path)
    {
        try
        {
            var counter = new CountingStream();
            using (var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var deflate = new DeflateStream(counter, CompressionLevel.Fastest, leaveOpen: true))
                input.CopyTo(deflate);
            return counter.Length;
        }
        catch (Exception ex)
        {
            Log.Write($"Zip estimate failed for {path}: {ex.Message}");
            return long.MaxValue;
        }
    }

    void Freeze(InputItem item, Exception ex, bool[] frozen, int i)
    {
        frozen[i] = true;
        Log.Error("Processing " + item.SourcePath, ex);
        AddWarningOnce(ex is UserFacingException ? $"{item.RelativePath}: {ex.Message}" : $"{item.RelativePath}: konnte nicht komprimiert werden.");
    }

    ProducedFile Safe(InputItem item, Func<ProducedFile> work)
    {
        try
        {
            return work();
        }
        catch (Exception ex)
        {
            Log.Error("Light pass " + item.SourcePath, ex);
            AddWarningOnce(ex is UserFacingException ? $"{item.RelativePath}: {ex.Message}" : $"{item.RelativePath}: unverändert übernommen.");
            return Unchanged(item);
        }
    }

    void AddWarningOnce(string warning)
    {
        lock (_result) { if (!_result.Warnings.Contains(warning)) _result.Warnings.Add(warning); }
    }

    static ProducedFile Unchanged(InputItem item) => new(item, item.SourcePath, item.RelativePath, item.Size, false);

    JobResult Finish(InputSet set, ProducedFile[] files, long target, bool forceZip)
    {
        _ct.ThrowIfCancellationRequested();
        _progress.Report(new JobProgress("Ergebnis wird gespeichert …", 1));
        var outputs = OutputPlanner.Deliver(set, files, _settings.Suffix, forceZip);
        _result.Outputs.AddRange(outputs);
        _result.BytesAfter = outputs.Sum(o => new FileInfo(o).Length);

        bool untouched = files.All(f => !f.Changed) && outputs.All(o => set.Items.Any(i => i.SourcePath.Equals(o, StringComparison.OrdinalIgnoreCase)));
        if (untouched)
        {
            _result.Title = "Schon optimal";
            _result.Detail = $"{Format.Size(_result.BytesAfter)} – kleiner geht’s nicht ohne Qualitätsverlust, Original wird verwendet";
        }
        else
        {
            _result.Title = outputs.Count == 1 && outputs[0].EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
                ? $"ZIP bereit · {Format.Files(files.Length)}"
                : $"{Format.Files(outputs.Count)} bereit";
            _result.Detail = $"{Format.Size(_result.BytesBefore)} → {Format.Size(_result.BytesAfter)}";
        }

        if (_result.BytesAfter > target)
            AddWarningOnce($"Größer als {Format.Megabytes(_targetMegabytes)} – evtl. lehnt der Mailserver ab.");
        return _result;
    }

    /// <summary>Write-only stream that just counts bytes.</summary>
    sealed class CountingStream : Stream
    {
        long _length;
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => _length;
        public override long Position { get => _length; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => _length += count;
        public override void Write(ReadOnlySpan<byte> buffer) => _length += buffer.Length;
    }
}
