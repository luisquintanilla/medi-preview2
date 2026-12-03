// S4 follow-up: does incremental re-ingest leave orphans for a document with more than 1,000 chunks?
//   ./run.ps1 s4-stores/paging.cs -Variant v7904        (SPIKE_STORES=inmemory,sqlite,qdrant,pgvector-local)
// VectorStoreWriter collects a document's old keys with GetAsync(filter, top: 1000, Skip = n) and no ordering,
// then deletes them after the upserts. If a store pages without a stable order, keys can be missed (orphans) or
// repeated. This spike ingests a large document, rewrites every chunk several times with other documents
// interleaved, and counts what is left. Offline: HashEmbedder, no model calls.
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.Markdig@$(Medi)
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property NoWarn=$(NoWarn);MEDI001;EXTEXP0019;MEDE0001;MEAI001;IL2026;IL3050

using System.Runtime.CompilerServices;
using Microsoft.Extensions.DataIngestion;
using Microsoft.Extensions.DataIngestion.Chunkers;
using Microsoft.ML.Tokenizers;
using SpikeKit;

const int Sections = 2400;
const int Revisions = 4;
// SPIKE_NEIGHBOR_SECTIONS grows the table (default 40) so Postgres can choose a parallel scan that really splits work.
int neighborSections = int.TryParse(Environment.GetEnvironmentVariable("SPIKE_NEIGHBOR_SECTIONS"), out int ns) ? ns : 40;
string variant = Environment.GetEnvironmentVariable("SPIKE_VARIANT") ?? "?";
string here = Here();
var tokenizer = TiktokenTokenizer.CreateForModel("gpt-4o");
string work = Path.Combine(Path.GetTempPath(), $"s4p-{Guid.NewGuid():N}");
Directory.CreateDirectory(work);
var report = new Report($"S4 paging, variant `{variant}`");
report.Line($"One document of {Sections} sections (one chunk each), re-ingested {Revisions} times with every chunk changed. Three neighbor documents ({neighborSections} sections each) are re-ingested between revisions so the store interleaves writes. Expected after every revision: records for the big document = its chunk count.");

string[] kinds = Environment.GetEnvironmentVariable("SPIKE_STORES") is { Length: > 0 } s
    ? s.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
    : ["inmemory", "sqlite", "qdrant", "pgvector-local"];

var rows = new List<object?[]>();
try
{
    foreach (string kind in kinds)
    {
        try { rows.AddRange(await Run(kind)); }
        catch (Exception e) { rows.Add([kind, "-", $"failed: {e.GetType().Name}: {e.Message.Split('\n')[0]}", "-", "-", "-", "-", "-"]); }
    }
}
finally
{
    try { Directory.Delete(work, recursive: true); } catch (IOException) { }
}

report.Table(["Store", "Revision", "Big doc chunks", "Records for big doc", "Orphans", "Writer-style paging (top 1000): rows / distinct / missed", "Same paging + OrderBy(Key): rows / distinct / missed", "Neighbor docs intact"], rows);
report.Write(Path.Combine(here, Environment.GetEnvironmentVariable("SPIKE_OUT") ?? "paging.md"));
Console.WriteLine("S4 paging: done");

async Task<List<object?[]>> Run(string kind)
{
    var result = new List<object?[]>();
    var store = Stores.Create(kind, new ContentEmbedder(new HashEmbedder(256)));
    var coll = store.GetIngestionRecordCollection<IngestionChunkVectorRecord>($"s4paging{kind.Replace("-", "")}", 256);
    await coll.EnsureCollectionDeletedAsync();
    var chunker = new HeaderChunker(new IngestionChunkerOptions(tokenizer) { MaxTokensPerChunk = 64, OverlapTokens = 0 });
    using var pipeline = new IngestionPipeline(new MarkdownReader(), chunker, new VectorStoreWriter<IngestionChunkVectorRecord>(coll));

    string dir = Directory.CreateDirectory(Path.Combine(work, kind)).FullName;
    var big = new FileInfo(Path.Combine(dir, "big.md"));
    var neighbors = Enumerable.Range(1, 3).Select(i => new FileInfo(Path.Combine(dir, $"n{i}.md"))).ToArray();

    for (int rev = 0; rev <= Revisions; rev++)
    {
        File.WriteAllText(big.FullName, string.Concat(Enumerable.Range(0, Sections).Select(i =>
            $"## Section {i}\n\nRevision {rev} paragraph {i}: the ferry leaves pier {i % 17} at {i % 24:00}:{i % 60:00}.\n\n")));
        foreach (var (n, i) in neighbors.Select((n, i) => (n, i)))
        {
            File.WriteAllText(n.FullName, string.Concat(Enumerable.Range(0, neighborSections).Select(j => $"## N{i} part {j}\n\nNeighbor {i} revision {rev} text {j}.\n\n")));
        }

        await foreach (var r in pipeline.ProcessAsync([neighbors[0], big, neighbors[1], neighbors[2]]))
        {
            if (!r.Succeeded) throw r.Exception!;
        }

        var all = new List<IngestionChunkVectorRecord>();
        await foreach (var r in coll.GetAsync(_ => true, top: 100_000)) all.Add(r);
        var bigRecords = all.Where(r => r.DocumentId == big.FullName).ToList();
        int expected = bigRecords.Count(r => (r.Content?.ToString() ?? "").Contains($"Revision {rev} ", StringComparison.Ordinal));

        // Same query shape as VectorStoreWriter.GetPreExistingChunksIdsAsync (Release: top 1000, Skip = keys so far, no OrderBy).
        var paged = new List<Guid>();
        int got;
        do
        {
            got = 0;
            await foreach (var r in coll.GetAsync(r => r.DocumentId == big.FullName, top: 1000, new() { Skip = paged.Count })) { paged.Add(r.Key); got++; }
        }
        while (got == 1000);
        int distinct = paged.Distinct().Count();
        int missed = bigRecords.Select(r => r.Key).Except(paged).Count();

        // Candidate fix: same paging with a stable order on the key.
        var ordered = new List<Guid>();
        do
        {
            got = 0;
            await foreach (var r in coll.GetAsync(r => r.DocumentId == big.FullName, top: 1000, new() { Skip = ordered.Count, OrderBy = o => o.Ascending(r => r.Key) })) { ordered.Add(r.Key); got++; }
        }
        while (got == 1000);
        int orderedMissed = bigRecords.Select(r => r.Key).Except(ordered).Count();

        bool neighborsOk = neighbors.All(n => all.Count(r => r.DocumentId == n.FullName) == neighborSections);
        result.Add([kind, rev, expected, bigRecords.Count, bigRecords.Count - expected, $"{paged.Count} / {distinct} / {missed}", $"{ordered.Count} / {ordered.Distinct().Count()} / {orderedMissed}", neighborsOk ? "yes" : "no"]);
    }

    await coll.EnsureCollectionDeletedAsync();
    return result;
}

static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
