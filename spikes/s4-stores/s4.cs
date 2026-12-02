// S4: keys and re-ingestion (decision A4).
//   ./run.ps1 s4-stores/s4.cs -Variant port
// Ingests the Markdown corpus into InMemory and SQLite-vec and checks: idempotent re-ingest, edited and emptied documents,
// deleted sources, moved folders, the default DocumentId and a relative-id workaround. Offline: HashEmbedder, no model calls.
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.Markdig@$(Medi)
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property NoWarn=$(NoWarn);MEDI001;EXTEXP0019;MEDE0001;MEAI001;IL2026;IL3050
#:property DefineConstants=$(DefineConstants);VARIANT_$(Variant.ToUpperInvariant())

using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DataIngestion;
using Microsoft.Extensions.DataIngestion.Chunkers;
using Microsoft.Extensions.VectorData;
using Microsoft.ML.Tokenizers;
using SpikeKit;

string variant = Environment.GetEnvironmentVariable("SPIKE_VARIANT") ?? "?";
string here = Here();
string corpus = Path.GetFullPath(Path.Combine(here, "..", "corpus", "docs"));
var tokenizer = TiktokenTokenizer.CreateForModel("gpt-4o");
var report = new Report($"S4 variant `{variant}`");
string work = Path.Combine(Path.GetTempPath(), $"s4-{Guid.NewGuid():N}");

try
{
    foreach (string kind in Environment.GetEnvironmentVariable("SPIKE_QDRANT") == "1" ? new[] { "inmemory", "sqlite", "qdrant" } : new[] { "inmemory", "sqlite" })
    {
        report.Line($"## Store: {kind}");
        await RunStore(kind);
    }
}
finally
{
    try { Directory.Delete(work, recursive: true); } catch (IOException) { }
}

report.Write(Path.Combine(here, "results.md"));
Console.WriteLine($"S4 {variant}: done");

async Task RunStore(string kind)
{
    string dirA = Copy(corpus, Path.Combine(work, kind, "a"));
    var counting = new CountingEmbeddingGenerator<string>(new HashEmbedder(256));
    var store = Stores.Create(kind, new ContentEmbedder(counting));
    var coll = store.GetIngestionRecordCollection($"s4{kind}", 256);
    var writer = new VectorStoreWriter<IngestionChunkVectorRecord>(coll);
    var chunker = new HeaderChunker(new IngestionChunkerOptions(tokenizer) { MaxTokensPerChunk = 200, OverlapTokens = 0 });
    using var pipeline = new IngestionPipeline(new MarkdownReader(), chunker, writer);

    async Task<(int ok, int failed, string? error)> Ingest(IEnumerable<FileInfo> files)
    {
        int ok = 0, failed = 0; string? err = null;
        await foreach (var r in pipeline.ProcessAsync(files))
        {
            if (r.Succeeded) ok++; else { failed++; err ??= $"{r.Exception!.GetType().Name}: {r.Exception.Message}"; }
        }
        return (ok, failed, err);
    }

    FileInfo[] Files(string dir) => new DirectoryInfo(dir).GetFiles("*.md").OrderBy(f => f.Name).ToArray();

    // 1. Idempotent re-ingest.
    var first = await Ingest(Files(dirA));
    var snap1 = await Snapshot(coll);
    int callsAfterFirst = counting.Inputs;
    var second = await Ingest(Files(dirA));
    var snap2 = await Snapshot(coll);
    int reembedded = counting.Inputs - callsAfterFirst;
    report.Line("### 1. Ingest the corpus twice, nothing changed");
    report.Table(["docs", "failed", "records after 1st", "records after 2nd", "distinct DocumentIds", "keys kept", "chunks re-embedded on 2nd run"],
        [[first.ok + first.failed, first.failed + second.failed, snap1.Count, snap2.Count, snap2.Select(r => r.DocumentId).Distinct().Count(),
          snap1.Select(r => r.Key).Intersect(snap2.Select(r => r.Key)).Count(), $"{reembedded} of {snap1.Count}"]]);
    if (first.error is not null) report.Line($"First error: {first.error}");
    string sampleId = snap2.First().DocumentId;
    report.Line($"Default DocumentId is an absolute path: {Path.IsPathRooted(sampleId)} (for example `{sampleId.Replace(work, "<temp>")}`).");

    // 2. Edit one document (remove an appendix) and re-ingest it.
    var target = Files(dirA).First(f => f.Name.StartsWith("fares", StringComparison.Ordinal));
    string original = File.ReadAllText(target.FullName);
    string removedMarker = "S4-REMOVED-MARKER";
    File.WriteAllText(target.FullName, original + $"\n\n## Appendix\n\n{removedMarker} paragraph that will be deleted.\n");
    await Ingest([target]);
    int withMarker = (await Snapshot(coll)).Count(r => r.DocumentId == target.FullName && Text(r).Contains(removedMarker, StringComparison.Ordinal));
    File.WriteAllText(target.FullName, original);
    await Ingest([target]);
    var snap3 = await Snapshot(coll);
    report.Line("### 2. Edit a document (remove an appendix) and re-ingest it");
    report.Table(["records with appendix before edit", "records with appendix after edit", "records for doc", "total records"],
        [[withMarker, snap3.Count(r => Text(r).Contains(removedMarker, StringComparison.Ordinal)), snap3.Count(r => r.DocumentId == target.FullName), snap3.Count]]);

    // 3. Empty a document and re-ingest it.
    var emptied = Files(dirA).First(f => f.Name.StartsWith("schedule", StringComparison.Ordinal));
    int beforeEmpty = (await Snapshot(coll)).Count(r => r.DocumentId == emptied.FullName);
    File.WriteAllText(emptied.FullName, "");
    var emptyRun = await Ingest([emptied]);
    int afterEmpty = (await Snapshot(coll)).Count(r => r.DocumentId == emptied.FullName);
    report.Line("### 3. Empty a document and re-ingest it");
    report.Table(["result", "records before", "records after (expected 0)"],
        [[emptyRun.failed == 0 ? "succeeded" : emptyRun.error, beforeEmpty, afterEmpty]]);
    File.WriteAllText(emptied.FullName, "\n<!-- intentionally blank -->\n");
    var blankRun = await Ingest([emptied]);
    int afterBlank = (await Snapshot(coll)).Count(r => r.DocumentId == emptied.FullName);
    report.Line("### 3b. Replace it with a document that has no content (an HTML comment only)");
    report.Table(["result", "records before", "records after (expected 0)"],
        [[blankRun.failed == 0 ? "succeeded" : blankRun.error, afterEmpty, afterBlank]]);

    // 4. Delete a source file. The pipeline has no purge API; this is the user code needed.
    var deleted = Files(dirA).Last();
    string deletedId = deleted.FullName;
    deleted.Delete();
    await Ingest(Files(dirA));
    int stale = (await Snapshot(coll)).Count(r => r.DocumentId == deletedId);
    var keys = new List<Guid>();
    await foreach (var r in coll.GetAsync(r => r.DocumentId == deletedId, top: 1000)) keys.Add(r.Key);
    await coll.DeleteAsync(keys);
    int afterPurge = (await Snapshot(coll)).Count(r => r.DocumentId == deletedId);
    report.Line("### 4. Delete a source file and re-ingest the folder");
    report.Table(["stale records after folder re-ingest", "after manual purge (GetAsync by DocumentId, DeleteAsync)"], [[stale, afterPurge]]);

    // 5. Same files, different folder (moved repo, other machine, container path).
    string dirB = Copy(dirA, Path.Combine(work, kind, "b"));
    int beforeMove = (await Snapshot(coll)).Count;
    await Ingest(Files(dirB));
    var snap5 = await Snapshot(coll);
    report.Line("### 5. Ingest the same files from another folder");
    report.Table(["records before", "records after", "distinct DocumentIds"], [[beforeMove, snap5.Count, snap5.Select(r => r.DocumentId).Distinct().Count()]]);

    // 6. Workaround: a reader wrapper that uses a stable relative identifier.
    var coll6 = store.GetIngestionRecordCollection($"s4{kind}rel", 256);
    using var relPipeline = new IngestionPipeline(new RelativeIdReader(new MarkdownReader(), dirA), chunker, new VectorStoreWriter<IngestionChunkVectorRecord>(coll6));
    await foreach (var _ in relPipeline.ProcessAsync(Files(dirA))) { }
    int relBefore = (await Snapshot(coll6)).Count;
    using var relPipelineB = new IngestionPipeline(new RelativeIdReader(new MarkdownReader(), dirB), chunker, new VectorStoreWriter<IngestionChunkVectorRecord>(coll6));
    await foreach (var _ in relPipelineB.ProcessAsync(Files(dirB))) { }
    var snap6 = await Snapshot(coll6);
    report.Line("### 6. Workaround: relative DocumentId via a reader wrapper, then ingest from the other folder");
    report.Table(["records from folder A", "records after folder B", "sample DocumentId"], [[relBefore, snap6.Count, snap6.First().DocumentId]]);
    report.Line("");
}

static async Task<List<IngestionChunkVectorRecord>> Snapshot(VectorStoreCollection<Guid, IngestionChunkVectorRecord> coll)
{
    var list = new List<IngestionChunkVectorRecord>();
    await foreach (var r in coll.GetAsync(_ => true, top: 100_000)) list.Add(r);
    return list;
}

static string Text(IngestionChunkVectorRecord r) => (r.Content as TextContent)?.Text ?? r.Content?.ToString() ?? "";

static string Copy(string from, string to)
{
    Directory.CreateDirectory(to);
    foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
    return to;
}

static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

// The pipeline calls ReadAsync(FileInfo), which uses FileInfo.FullName as the identifier. MarkdownReader is sealed,
// so a stable id needs a wrapper reader.
sealed class RelativeIdReader(IngestionDocumentReader inner, string root) : IngestionDocumentReader
{
    public override Task<IngestionDocument> ReadAsync(FileInfo source, string identifier, string? mediaType = null, CancellationToken cancellationToken = default)
        => inner.ReadAsync(source, Path.GetRelativePath(root, source.FullName).Replace('\\', '/'), mediaType, cancellationToken);

    public override Task<IngestionDocument> ReadAsync(Stream source, string identifier, string mediaType, CancellationToken cancellationToken = default)
        => inner.ReadAsync(source, identifier, mediaType, cancellationToken);
}
