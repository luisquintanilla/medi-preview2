// S8: content-fidelity audit for MarkdownReader ("nothing silently dropped").
// Word recall = share of distinct source words that appear in the final chunks (HeaderChunker with a large budget,
// so any loss is the reader's). Also probes OverlapTokens (dotnet/extensions#7825) and, when SPIKE_OLLAMA=1,
// the SemanticSimilarityChunker context-length failure (dotnet/extensions#7297).
//   ./run.ps1 s8-fidelity/s8.cs -Variant <v0|port|v7904>
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.Markdig@$(Medi)
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property NoWarn=$(NoWarn);MEDI001;EXTEXP0019;MEDE0001;MEAI001;IL2026;IL3050
#:property DefineConstants=$(DefineConstants);VARIANT_$(Variant.ToUpperInvariant())

using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DataIngestion;
using Microsoft.Extensions.DataIngestion.Chunkers;
using Microsoft.ML.Tokenizers;
using SpikeKit;

string variant = Environment.GetEnvironmentVariable("SPIKE_VARIANT") ?? "port";
string here = Path.GetDirectoryName(Here())!;
string corpus = Path.Combine(here, "..", "corpus", "docs");
string work = Directory.CreateTempSubdirectory("s8-").FullName;
var tokenizer = TiktokenTokenizer.CreateForModel("gpt-4o");

var fixtures = new (string Name, string Issue, string Markdown)[]
{
    ("nested-list", "7993", "# Access\n\n- Platform north\n  - Elevator beside gate seven\n    - Braille signage near ramp\n- Platform south\n"),
    ("ordered-list", "7993", "# Steps\n\n1. Tap your card\n2. Board the train\n3. Tap out at destination\n"),
    ("code-block", "7993", "# Api\n\n```csharp\nvar fare = Fares.Calculate(zone);\n```\n"),
    ("html-block", "7993", "# Notice\n\n<div class=\"notice\">\nService suspended Sunday evenings\n</div>\n"),
    ("math-block", "7993", "# Formula\n\n$$\nfare = base + zones \\times rate\n$$\n"),
    ("task-list", "7982", "# Checklist\n\n- [ ] Report lost umbrella\n- [x] Visit property office\n"),
    ("table-empty-cell", "7956", "# Fares\n\n| Zone | Fare |\n|---|---|\n| one | |\n| two | 3.50 |\n"),
    ("autolink", "7788", "# Contact\n\nWrite to <https://example.org/help> for assistance.\n"),
    ("html-entity", "7788", "# Legal\n\nFares &amp; zones &copy; Harbor Line\n"),
    ("empty-file", "S4", ""),
    ("comment-only", "S4", "<!-- draft placeholder -->\n"),
};

var rows = new List<object?[]>();
foreach (var (name, issue, markdown) in fixtures)
{
    rows.Add(await Audit(name, issue, markdown));
}

foreach (var file in Directory.GetFiles(corpus, "*.md").Order())
{
    rows.Add(await Audit("corpus/" + Path.GetFileName(file), "-", File.ReadAllText(file)));
}

var report = new Report($"S8 fidelity: {variant}")
    .Line("Recall = distinct source words found in the final chunks. HeaderChunker with MaxTokensPerChunk=4000, so losses come from the reader.")
    .Line("")
    .Table(["Fixture", "Shape from", "Outcome", "Chunks", "Recall", "Missing words"], rows);

report.Line("").Line("## OverlapTokens (dotnet/extensions#7825)").Line("");
report.Line($"- HeaderChunker: {await Overlap(useHeader: true)}");
report.Line($"- DocumentTokenChunker: {await Overlap(useHeader: false)}");

if (Environment.GetEnvironmentVariable("SPIKE_OLLAMA") == "1" || Environment.GetEnvironmentVariable("SPIKE_ENDPOINT") is { Length: > 0 })
{
    report.Line("").Line("## SemanticSimilarityChunker context length (dotnet/extensions#7297)").Line("");
    report.Line($"- {await SemanticLongParagraph()}");
}

report.Write(Path.Combine(here, $"results-{variant}.md"));
Directory.Delete(work, recursive: true);

async Task<object?[]> Audit(string name, string issue, string markdown)
{
    string path = Path.Combine(work, Path.GetFileName(name.EndsWith(".md") ? name : name + ".md"));
    File.WriteAllText(path, markdown);
    var expected = Words(Reference(markdown));
    try
    {
        var document = await new MarkdownReader().ReadAsync(new FileInfo(path));
        var chunks = await Chunk(new HeaderChunker(new IngestionChunkerOptions(tokenizer) { MaxTokensPerChunk = 4000 }), document);
        var actual = Words(string.Join("\n", chunks));
        var missing = expected.Where(w => !actual.Contains(w)).ToList();
        string recall = expected.Count == 0 ? "n/a (no words)" : $"{100.0 * (expected.Count - missing.Count) / expected.Count:0.0}%";
        return [name, issue, "ok", chunks.Count, recall, string.Join(" ", missing.Take(12))];
    }
    catch (Exception ex)
    {
        return [name, issue, $"**{ex.GetType().Name}**: {FirstLine(ex.Message)}", "-", "0%", ""];
    }
}

async Task<string> Overlap(bool useHeader)
{
    var sentences = Enumerable.Range(1, 40).Select(i => $"Sentence n{i} describes harbor line service detail n{i}.");
    string path = Path.Combine(work, "overlap.md");
    File.WriteAllText(path, "# Long\n\n" + string.Join("\n\n", sentences) + "\n");
    var document = await new MarkdownReader().ReadAsync(new FileInfo(path));
    var options = new IngestionChunkerOptions(tokenizer) { MaxTokensPerChunk = 60, OverlapTokens = 20 };
    var chunks = useHeader
        ? await Chunk(new HeaderChunker(options), document)
        : await Chunk(new DocumentTokenChunker(options), document);
    int overlapping = 0;
    for (int i = 1; i < chunks.Count; i++)
    {
        var head = string.Join(" ", Regex.Matches(chunks[i], @"\w+").Take(4).Select(m => m.Value));
        if (head.Length > 0 && Regex.Replace(chunks[i - 1], @"\W+", " ").Contains(head, StringComparison.Ordinal))
        {
            overlapping++;
        }
    }

    return $"MaxTokensPerChunk=60, OverlapTokens=20 → {chunks.Count} chunks, {overlapping}/{Math.Max(0, chunks.Count - 1)} adjacent pairs overlap";
}

async Task<string> SemanticLongParagraph()
{
#if VARIANT_V0
    await Task.CompletedTask;
    return "skipped on v0";
#else
    string paragraph = string.Join(" ", Enumerable.Range(1, 2500).Select(i => $"harbor{i % 97} service"));
    string path = Path.Combine(work, "long.md");
    File.WriteAllText(path, "# Long\n\n" + paragraph + "\n\nShort closing paragraph.\n");
    var document = await new MarkdownReader().ReadAsync(new FileInfo(path));
    var chunker = new SemanticSimilarityChunker(
        new TextContentEmbedder(Models.Embedder()), new IngestionChunkerOptions(tokenizer) { MaxTokensPerChunk = 512 });
    int tokens = tokenizer.CountTokens(paragraph);
    try
    {
        var chunks = await Chunk(chunker, document);
        return $"{Models.EmbeddingModel}: {tokens}-token paragraph → ok, {chunks.Count} chunks, longest {chunks.Max(c => tokenizer.CountTokens(c))} tokens";
    }
    catch (Exception ex)
    {
        return $"{Models.EmbeddingModel}: {tokens}-token paragraph → **{ex.GetType().Name}**: {FirstLine(ex.Message)}";
    }
#endif
}

#if VARIANT_V0
static async Task<List<string>> Chunk(IngestionChunker<string> chunker, IngestionDocument document)
{
    var list = new List<string>();
    await foreach (var chunk in chunker.ProcessAsync(document))
    {
        list.Add(chunk.Content);
    }

    return list;
}
#else
static async Task<List<string>> Chunk(IngestionChunker chunker, IngestionDocument document)
{
    var list = new List<string>();
    await foreach (var chunk in chunker.ProcessAsync(document))
    {
        list.Add((chunk.Content as TextContent)?.Text ?? chunk.Content.ToString() ?? "");
    }

    return list;
}
#endif

// Source text with only Markdown syntax removed: HTML tags (not autolinks), comments, entities, link targets,
// fence info strings and task-list boxes.
static string Reference(string markdown)
{
    string s = Regex.Replace(markdown, "<!--.*?-->", " ", RegexOptions.Singleline);
    s = Regex.Replace(s, @"<(?![^>]*(://|@))/?[A-Za-z][^>]*>", " ");
    s = Regex.Replace(s, @"&\w+;", " ");
    s = Regex.Replace(s, @"\]\([^)]*\)", "]");
    s = Regex.Replace(s, @"^```\w*", "", RegexOptions.Multiline);
    s = Regex.Replace(s, @"^\s*[-*]\s\[[ xX]\]", "-", RegexOptions.Multiline);
    return s;
}

static HashSet<string> Words(string text) =>
    Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{N}]+").Select(m => m.Value).ToHashSet();

static string FirstLine(string s) => s.Split('\n')[0].Trim();

static string Here([CallerFilePath] string path = "") => path;

sealed class TextContentEmbedder(IEmbeddingGenerator<string, Embedding<float>> inner) : IEmbeddingGenerator<TextContent, Embedding<float>>
{
    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<TextContent> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default) =>
        inner.GenerateAsync(values.Select(v => v.Text), options, cancellationToken);

    public object? GetService(Type serviceType, object? serviceKey = null) => inner.GetService(serviceType, serviceKey);

    public void Dispose() => inner.Dispose();
}
