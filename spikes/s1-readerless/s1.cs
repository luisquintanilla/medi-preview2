// S1: readerless pipeline shape (decision A1).
//   ./run.ps1 s1-readerless/s1.cs -Variant <port|v7488|v7454|v7904>
// Ingests in-memory "rows" (no files) and measures: user code needed, fault isolation and orphaned chunks,
// telemetry on failure, cancellation behavior, metadata handling and throughput. Offline: uses HashEmbedder, no model calls.
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property NoWarn=$(NoWarn);MEDI001;EXTEXP0019;MEDE0001;MEAI001;IL2026;IL3050
#:property DefineConstants=$(DefineConstants);VARIANT_$(Variant.ToUpperInvariant())

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DataIngestion;
using Microsoft.Extensions.DataIngestion.Chunkers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.VectorData;
using Microsoft.ML.Tokenizers;
using SpikeKit;

string variant = Environment.GetEnvironmentVariable("SPIKE_VARIANT") ?? "?";
var tokenizer = TiktokenTokenizer.CreateForModel("gpt-4o");
var report = new Report($"S1 variant `{variant}`");
var activities = new ConcurrentBag<Activity>();
using var listener = new ActivityListener
{
    ShouldListenTo = s => s.Name.Contains("DataIngestion", StringComparison.Ordinal),
    Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
    ActivityStopped = activities.Add,
};
ActivitySource.AddActivityListener(listener);

// ---- 1. rows -> docs ----
{
    var rows = Data.Rows(20, 4);
    var (coll, pipeline) = Make(rows, chunkTokens: 60, batchTokens: 10_000);
    var outcomes = await Ingest.Sequential(pipeline, rows, default);
    var ids = await Store.DocumentIds(coll);
    report.Line("### 1. Rows to documents");
    report.Table(["docs in", "succeeded", "records", "distinct DocumentIds", "sample DocumentId"],
        [[rows.Count, outcomes.Count(o => o.Error is null), ids.Count, ids.Distinct().Count(), Report.Redact(ids.FirstOrDefault() ?? "")]]);
}

// ---- 2. fault isolation and orphans ----
foreach (int batchTokens in new[] { 1, 10_000 })
{
    activities.Clear();
    var logs = new CapturingLoggerFactory();
    var rows = Data.Rows(8, 6);
    var (coll, pipeline) = Make(rows, chunkTokens: 40, batchTokens: batchTokens, logs);
    pipeline.ChunkProcessors.Add(new ThrowOnDocument("ticket-0004", afterChunks: 2));
    List<Outcome> outcomes;
    string escaped = "none";
    try { outcomes = await Ingest.Sequential(pipeline, rows, default); }
    catch (Exception ex) { outcomes = []; escaped = ex.GetType().Name; }
    var ids = await Store.DocumentIds(coll);
    bool errorSpan = activities.Any(a => a.Status == ActivityStatusCode.Error);
    report.Line($"### 2. Fault on ticket-0004 after 2 chunks (BatchTokenCount={batchTokens})");
    report.Table(["results", "failed", "escaped to caller", "later docs ingested", "orphan records for failed doc", "error span", "error logs"],
        [[outcomes.Count, outcomes.Count(o => o.Error is not null), escaped,
          ids.Distinct().Count(i => string.CompareOrdinal(i, "ticket-0004") > 0),
          ids.Count(i => i == "ticket-0004"), errorSpan, logs.Errors]]);

    // Re-ingest after the fault is fixed: does incremental ingestion clean the orphans?
    pipeline.ChunkProcessors.Clear();
    await Ingest.Sequential(pipeline, rows.Where(r => r.Id == "ticket-0004").ToList(), default);
    int after = (await Store.DocumentIds(coll)).Count(i => i == "ticket-0004");
    int clean = (await Store.DocumentIds(coll)).Count(i => i == "ticket-0003");
    report.Line($"After re-ingesting ticket-0004 without the fault: {after} records for it (a same-size healthy doc has {clean}).");
}

// ---- 3. metadata from a chunk processor with the default record type ----
{
    var rows = Data.Rows(2, 2);
    var (coll, pipeline) = Make(rows, chunkTokens: 60, batchTokens: 10_000);
    pipeline.ChunkProcessors.Add(new AddMetadata());
    var outcomes = await Ingest.Sequential(pipeline, rows, default);
    report.Line("### 3. Chunk metadata (as enrichers add) with default `IngestionChunkVectorRecord`");
    report.Table(["results", "failed", "first error"],
        [[outcomes.Count, outcomes.Count(o => o.Error is not null), outcomes.FirstOrDefault(o => o.Error is not null)?.Error?.GetType().Name + ": " + outcomes.FirstOrDefault(o => o.Error is not null)?.Error?.Message]]);
}

// ---- 4. cancellation mid-run ----
{
    var rows = Data.Rows(20, 3);
    var (coll, pipeline) = Make(rows, chunkTokens: 60, batchTokens: 10_000);
    using var cts = new CancellationTokenSource();
    pipeline.ChunkProcessors.Add(new CancelOnDocument("ticket-0005", cts));
    List<Outcome> outcomes = [];
    string escaped = "none";
    var sw = Stopwatch.StartNew();
    try { outcomes = await Ingest.Sequential(pipeline, rows, cts.Token, outcomes); }
    catch (Exception ex) { escaped = ex.GetType().Name; }
    var ids = await Store.DocumentIds(coll);
    report.Line("### 4. Cancellation requested while ticket-0005 is processed (20 docs)");
    report.Table(["results yielded", "results with OCE", "escaped to caller", "docs in store", "docs after cancel"],
        [[outcomes.Count, outcomes.Count(o => o.Error is OperationCanceledException), escaped, ids.Distinct().Count(),
          ids.Distinct().Count(i => string.CompareOrdinal(i, "ticket-0005") > 0)]]);
}

// ---- 5. throughput ----
{
    var rows = Data.Rows(1000, 3);
    var results = new List<object?[]>();
    foreach (int dop in new[] { 1, 8 })
    {
        var embedder = new HashEmbedder(256, delayMs: 5);
        var (coll, pipeline) = Make(rows, chunkTokens: 200, batchTokens: 10_000, embedder: embedder);
        var sw = Stopwatch.StartNew();
        var outcomes = dop == 1 ? await Ingest.Sequential(pipeline, rows, default) : await Ingest.Parallel(pipeline, rows, dop, default);
        sw.Stop();
        var ids = await Store.DocumentIds(coll);
        results.Add([dop, outcomes.Count(o => o.Error is null), ids.Distinct().Count(), ids.Count, $"{rows.Count / sw.Elapsed.TotalSeconds:F0}"]);
    }
    report.Line("### 5. Throughput: 1000 rows, 5 ms simulated embedding latency per call");
    report.Table(["degree of parallelism", "succeeded", "docs in store", "records", "docs/s"], results);
}

report.Write(Path.Combine(Environment.CurrentDirectory, "results.md"));
Console.WriteLine($"S1 {variant}: done");

(VectorStoreCollection<Guid, IngestionChunkVectorRecord>, IngestionPipeline) Make(
    IReadOnlyList<Row> rows, int chunkTokens, int batchTokens, ILoggerFactory? logs = null, HashEmbedder? embedder = null)
{
    var store = Stores.InMemory(new ContentEmbedder(embedder ?? new HashEmbedder(256)));
    var coll = store.GetIngestionRecordCollection("s1", 256);
    var writer = new VectorStoreWriter<IngestionChunkVectorRecord>(coll, new() { BatchTokenCount = batchTokens });
    var chunker = new DocumentTokenChunker(new IngestionChunkerOptions(tokenizer) { MaxTokensPerChunk = chunkTokens, OverlapTokens = 0 });
    return (coll, Ingest.NewPipeline(rows, chunker, writer, logs));
}

record Row(string Id, string Title, string[] Paragraphs);
record Outcome(string Id, Exception? Error);

static class Data
{
    const string Lorem = "The customer reports that the ferry app shows the wrong departure time after the timetable change and asks for a refund of the unused return ticket.";
    public static List<Row> Rows(int n, int paragraphs) => Enumerable.Range(1, n)
        .Select(i => new Row($"ticket-{i:D4}", $"Ticket {i}", Enumerable.Range(1, paragraphs).Select(p => $"Paragraph {p} of ticket {i}. {Lorem}").ToArray()))
        .ToList();

    // The user code every readerless variant needs: map a row to an IngestionDocument.
    public static IngestionDocument ToDocument(Row row)
    {
#if VARIANT_V7904
        // v7904 moves the element graph to Microsoft.Extensions.Documents (Extraction* types, string roles).
        var section = new Microsoft.Extensions.Documents.ExtractionDocumentSection();
        section.Elements.Add(new Microsoft.Extensions.Documents.ExtractionDocumentTextElement(new TextContent($"# {row.Title}"), role: "heading") { HeadingLevel = 1 });
        foreach (var p in row.Paragraphs) section.Elements.Add(new Microsoft.Extensions.Documents.ExtractionDocumentTextElement(new TextContent(p)));
        var doc = new IngestionDocument(row.Id);
        doc.Sections.Add(section);
        return doc;
#else
        var section = new IngestionDocumentSection();
        section.Elements.Add(new IngestionDocumentHeader($"# {row.Title}") { Level = 1 });
        foreach (var p in row.Paragraphs) section.Elements.Add(new IngestionDocumentParagraph(p));
        var doc = new IngestionDocument(row.Id);
        doc.Sections.Add(section);
        return doc;
#endif
    }
}

static class Ingest
{
#if VARIANT_PORT || VARIANT_V0
    // Workaround on the shipped shape: fake FileInfo per row plus a reader that ignores the file system.
    public static IngestionPipeline NewPipeline(IReadOnlyList<Row> rows, IngestionChunker c, IngestionChunkWriter w, ILoggerFactory? logs)
        => new(new RowReader(rows), c, w, null, logs);

    public static async Task<List<Outcome>> Sequential(IngestionPipeline p, IReadOnlyList<Row> rows, CancellationToken ct, List<Outcome>? sink = null)
    {
        sink ??= [];
        await foreach (var r in p.ProcessAsync(rows.Select(r => new FileInfo(r.Id)), ct)) sink.Add(new(r.DocumentId, r.Exception));
        return sink;
    }

    public static async Task<List<Outcome>> Parallel(IngestionPipeline p, IReadOnlyList<Row> rows, int dop, CancellationToken ct)
    {
        var bag = new ConcurrentBag<Outcome>();
        await Task.WhenAll(rows.Chunk((rows.Count + dop - 1) / dop).Select(async part =>
        {
            await foreach (var r in p.ProcessAsync(part.Select(r => new FileInfo(r.Id)), ct)) bag.Add(new(r.DocumentId, r.Exception));
        }));
        return bag.ToList();
    }

    sealed class RowReader(IReadOnlyList<Row> rows) : IngestionDocumentReader
    {
        readonly Dictionary<string, Row> _byId = rows.ToDictionary(r => r.Id);
        public override Task<IngestionDocument> ReadAsync(FileInfo source, string identifier, string? mediaType = null, CancellationToken cancellationToken = default)
            => Task.FromResult(Data.ToDocument(_byId[source.Name]));
        public override Task<IngestionDocument> ReadAsync(Stream source, string identifier, string mediaType, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
#elif VARIANT_V7454
    public static IngestionPipeline NewPipeline(IReadOnlyList<Row> rows, IngestionChunker c, IngestionChunkWriter w, ILoggerFactory? logs)
        => new(c, w, null, logs);

    public static async Task<List<Outcome>> Sequential(IngestionPipeline p, IReadOnlyList<Row> rows, CancellationToken ct, List<Outcome>? sink = null)
    {
        sink ??= [];
        await foreach (var r in p.ProcessAsync(Docs(rows), ct)) sink.Add(new(r.DocumentId, r.Exception));
        return sink;
    }

    public static async Task<List<Outcome>> Parallel(IngestionPipeline p, IReadOnlyList<Row> rows, int dop, CancellationToken ct)
    {
        var bag = new ConcurrentBag<Outcome>();
        await Task.WhenAll(rows.Chunk((rows.Count + dop - 1) / dop).Select(async part =>
        {
            await foreach (var r in p.ProcessAsync(Docs(part), ct)) bag.Add(new(r.DocumentId, r.Exception));
        }));
        return bag.ToList();
    }

    // Typical user source: does not observe the token itself.
    static async IAsyncEnumerable<IngestionDocument> Docs(IEnumerable<Row> rows)
    {
        foreach (var r in rows) { await Task.Yield(); yield return Data.ToDocument(r); }
    }
#else // v7488, v7904: Task<IngestionDocument> ProcessAsync(IngestionDocument); the caller owns the loop and error handling.
    public static IngestionPipeline NewPipeline(IReadOnlyList<Row> rows, IngestionChunker c, IngestionChunkWriter w, ILoggerFactory? logs)
        => new(c, w, null, logs);

    public static async Task<List<Outcome>> Sequential(IngestionPipeline p, IReadOnlyList<Row> rows, CancellationToken ct, List<Outcome>? sink = null)
    {
        sink ??= [];
        foreach (var row in rows) sink.Add(await One(p, row, ct));
        return sink;
    }

    public static async Task<List<Outcome>> Parallel(IngestionPipeline p, IReadOnlyList<Row> rows, int dop, CancellationToken ct)
    {
        var bag = new ConcurrentBag<Outcome>();
        await System.Threading.Tasks.Parallel.ForEachAsync(rows, new ParallelOptions { MaxDegreeOfParallelism = dop, CancellationToken = ct },
            async (row, t) => bag.Add(await One(p, row, t)));
        return bag.ToList();
    }

    static async Task<Outcome> One(IngestionPipeline p, Row row, CancellationToken ct)
    {
        try { await p.ProcessAsync(Data.ToDocument(row), ct); return new(row.Id, null); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { return new(row.Id, ex); }
    }
#endif
}

static class Store
{
    public static async Task<List<string>> DocumentIds(VectorStoreCollection<Guid, IngestionChunkVectorRecord> coll)
    {
        var ids = new List<string>();
        await foreach (var r in coll.GetAsync(_ => true, top: 100_000)) ids.Add(r.DocumentId);
        return ids;
    }
}

sealed class ThrowOnDocument(string id, int afterChunks) : IngestionChunkProcessor
{
    public override async IAsyncEnumerable<IngestionChunk> ProcessAsync(IAsyncEnumerable<IngestionChunk> chunks, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        int n = 0;
        await foreach (var c in chunks.WithCancellation(cancellationToken))
        {
            if (c.Document.Identifier == id && ++n > afterChunks) throw new InvalidOperationException("simulated enricher failure");
            yield return c;
        }
    }
}

sealed class CancelOnDocument(string id, CancellationTokenSource cts) : IngestionChunkProcessor
{
    public override async IAsyncEnumerable<IngestionChunk> ProcessAsync(IAsyncEnumerable<IngestionChunk> chunks, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var c in chunks)
        {
            if (c.Document.Identifier == id && !cts.IsCancellationRequested) cts.Cancel();
            yield return c;
        }
    }
}

sealed class AddMetadata : IngestionChunkProcessor
{
    public override async IAsyncEnumerable<IngestionChunk> ProcessAsync(IAsyncEnumerable<IngestionChunk> chunks, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var c in chunks.WithCancellation(cancellationToken))
        {
            c.Metadata["summary"] = "short summary";
            yield return c;
        }
    }
}

sealed class CapturingLoggerFactory : ILoggerFactory, ILogger
{
    int _errors;
    public int Errors => _errors;
    public ILogger CreateLogger(string categoryName) => this;
    public void AddProvider(ILoggerProvider provider) { }
    public void Dispose() { }
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (logLevel >= LogLevel.Error) Interlocked.Increment(ref _errors);
    }
}
