// S9 part 1: does dotnet/extensions#7963 (GetText / EnumerateContent) change what MEDI chunks and cites?
// Extracts ten hard ParseBench-2 pages once per provider, then scores the SAME ExtractionDocument four ways:
//   A  the obvious two-level loop over text elements (what app code writes first)
//   E  document.GetText() from #7963 (only on the v7963 variant)
//   S  the text MEDI chunks with SectionChunker (what gets embedded)
//   H  the same with HeaderChunker
// It also measures what happens to image text (OCR) and to chunk.SourceElements.
// Corpus: PARSEBENCH_DIR = folder with <id>.pdf and <id>.test.json (fetched by the samples harness, never committed).
//   SPIKE_CLOUD=1 ./run.ps1 s9-pr-evidence/reading.cs -Variant v7963 -- pdfpig,di,cu-layout,cu-document,mistral
//   add --enrich to run ImageAlternativeTextEnricher (local vision model) on Document Intelligence figure crops first.
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.DocumentExtraction@$(Medi)
#:package Microsoft.Extensions.DocumentExtraction.Abstractions@$(Medi)
#:package CommunityToolkit.DocumentExtraction.PdfPig@1.0.0-spike.ctk102
#:package CommunityToolkit.DocumentExtraction.AzureDocumentIntelligence@1.0.0-spike.ctk102
#:package CommunityToolkit.DocumentExtraction.AzureContentUnderstanding@1.0.0-spike.ctk102
#:package CommunityToolkit.DocumentExtraction.Mistral@1.0.0-spike.ctk102
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);VARIANT_$(Variant)
#:property NoWarn=$(NoWarn);MEDI001;EXTEXP0019;MEDE0001;MEAI001;IL2026;IL3050;CTDE0001

using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CommunityToolkit.DocumentExtraction.AzureContentUnderstanding;
using CommunityToolkit.DocumentExtraction.AzureDocumentIntelligence;
using CommunityToolkit.DocumentExtraction.Mistral;
using CommunityToolkit.DocumentExtraction.PdfPig;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DataIngestion;
using Microsoft.Extensions.DataIngestion.Chunkers;
using Microsoft.Extensions.DocumentExtraction;
using Microsoft.Extensions.Documents;
using Microsoft.ML.Tokenizers;
using SpikeKit;
using UglyToad.PdfPig.DocumentLayoutAnalysis.PageSegmenter;

string variant = Environment.GetEnvironmentVariable("SPIKE_VARIANT") ?? "v7904";
bool enrich = args.Contains("--enrich");
string[] providers = args.Where(a => !a.StartsWith("--")).SelectMany(a => a.Split(',')).DefaultIfEmpty("pdfpig,di,cu-layout,cu-document,mistral").SelectMany(a => a.Split(',')).ToArray();
string corpusDir = Environment.GetEnvironmentVariable("PARSEBENCH_DIR") ?? throw new InvalidOperationException("Set PARSEBENCH_DIR.");
var pages = Directory.GetFiles(corpusDir, "*.pdf").Order().Select(p => (Id: Path.GetFileNameWithoutExtension(p), Pdf: p)).ToList();
var tokenizer = TiktokenTokenizer.CreateForModel("gpt-4o");
using var vision = Models.Chat(Models.VisionModel);

var rows = new List<object?[]>();
var imageRows = new List<object?[]>();
foreach (string provider in providers)
{
    foreach (var (id, pdf) in pages)
    {
        HashSet<string> truth = GroundTruthTokens(Path.Combine(corpusDir, id + ".test.json"));
        IngestionDocument ingestion;
        try
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    ingestion = await new DocumentExtractionReader(Provider(provider)).ReadAsync(new FileInfo(pdf));
                    break;
                }
                catch (HttpRequestException ex) when (ex.Message.Contains("429") && attempt < 6)
                {
                    await Task.Delay(TimeSpan.FromSeconds(20 * (attempt + 1)));
                }
            }
            if (enrich)
            {
                ingestion = await new ImageAlternativeTextEnricher(new EnricherOptions(vision)).ProcessAsync(ingestion);
            }
        }
        catch (Exception ex)
        {
            rows.Add([provider, Short(id), $"failed: {ex.GetType().Name}", null, null, null, null, null, null, null, null]);
            Console.WriteLine($"{provider} {id}: {ex.GetType().Name}: {Report.Redact(ex.Message.Split('\n')[0])}");
            continue;
        }

        ExtractionDocument doc = ingestion.ExtractedDocument;
        try
        {
        double a = Recall(TwoLevelLoop(doc), truth);
#if VARIANT_v7963
        string e = Recall(doc.GetText(), truth).ToString("0.00");
#else
        string e = "-";
#endif
        var (sectionText, sectionChunks, sectionNote) = await ChunkWithFallbackAsync(o => new SectionChunker(o), ingestion, tokenizer);
        var (headerText, _, headerNote) = await ChunkWithFallbackAsync(o => new HeaderChunker(o), ingestion, tokenizer);
        HashSet<string> sectionTokens = Tokens(sectionText);

        // Image text: what the provider recognized in figures, and whether it reaches the chunks.
        var images = All(doc).OfType<ExtractionDocumentImageElement>().ToList();
        var ocrTruth = images.Where(i => !string.IsNullOrWhiteSpace(i.Text)).SelectMany(i => Tokens(i.Text!)).Where(truth.Contains).ToHashSet();
        int ocrLost = ocrTruth.Count(t => !sectionTokens.Contains(t));
        foreach (var image in images.Where(i => !string.IsNullOrWhiteSpace(i.Text)))
        {
            var mine = Tokens(image.Text!).Where(truth.Contains).ToHashSet();
            imageRows.Add([provider, Short(id), Words(image.Text!), Words(image.AlternativeText ?? ""), mine.Count, mine.Count(t => !sectionTokens.Contains(t))]);
        }

        // SourceElements: how many are containers rather than the leaves whose text is in the chunk.
        int sources = sectionChunks.Sum(c => c.SourceElements.Count);
        int containers = sectionChunks.Sum(c => c.SourceElements.Count(s => s is ExtractionDocumentSection));
#if VARIANT_v7963
        // What a citation UI gets if it renders each source with #7963's GetText(): all sources vs leaves only.
        long allWords = sectionChunks.Sum(c => Words(string.Join("\n", c.SourceElements.Select(s => s.GetText()))));
        long leafWords = sectionChunks.Sum(c => Words(string.Join("\n", c.SourceElements.Where(s => s is not ExtractionDocumentSection).Select(s => s.GetText()))));
        long chunkWords = sectionChunks.Sum(c => Words(ChunkText(c)));
        string sourceText = $"{(double)allWords / Math.Max(1, chunkWords):0.0}x / {(double)leafWords / Math.Max(1, chunkWords):0.0}x";
#else
        string sourceText = "-";
#endif
        rows.Add([provider, Short(id), a.ToString("0.00"), e, Recall(sectionText, truth).ToString("0.00") + sectionNote, Recall(headerText, truth).ToString("0.00") + headerNote,
            Hash(sectionText), $"{images.Count}/{images.Count(i => !string.IsNullOrWhiteSpace(i.Text))}/{images.Count(i => !string.IsNullOrWhiteSpace(i.Text) && !string.IsNullOrWhiteSpace(i.AlternativeText))}",
            ocrTruth.Count == 0 ? "-" : $"{ocrLost}/{ocrTruth.Count}", $"{containers}/{sources}", sourceText]);
        Console.WriteLine($"{provider,-12} {Short(id),-40} A={a:0.00} E={e} S={Recall(sectionText, truth):0.00} H={Recall(headerText, truth):0.00} img={images.Count} lost={ocrLost}/{ocrTruth.Count}");
        }
        catch (Exception ex)
        {
            string at = ex.StackTrace?.Split('\n').FirstOrDefault()?.Trim() ?? "";
            rows.Add([provider, Short(id), $"scoring failed: {ex.GetType().Name} {at}", null, null, null, null, null, null, null, null]);
            Console.WriteLine($"{provider} {id}: scoring {ex.GetType().Name} {at}");
        }
    }
}

var report = new Report($"S9 reading: {variant}{(enrich ? " + ImageAlternativeTextEnricher" : "")}")
    .Line($"Providers from CommunityToolkit/AI#102 head (main + #102). MEDI {variant}. Chunkers 256 tokens (o200k). Recall = share of the page's ground-truth tokens (same tokenizer as the samples harness).")
    .Line("")
    .Table(["Provider", "Page", "A loop", "E GetText", "S SectionChunker", "H HeaderChunker", "S hash", "Images / with OCR / with OCR+alt", "OCR truth tokens lost in chunks", "Containers / sources", "Source text vs chunk (all / leaves)"], rows)
    .Line("")
    .Line("Images with recognized text (word counts only):")
    .Table(["Provider", "Page", "image.Text words", "image.AlternativeText words", "OCR truth tokens", "missing from chunks"], imageRows);
string resultsPath = Path.Combine(Here(), $"reading-{variant}{(enrich ? "-enrich" : "")}.md");
File.Delete(resultsPath);
report.Write(resultsPath);

DocumentExtractionClient Provider(string name) => name switch
{
    "pdfpig" => new PdfPigDocumentExtractionClient(DocstrumBoundingBoxes.Instance),
    "di" => new DocumentIntelligenceExtractionClient(Cloud("AZURE_DOCUMENT_INTELLIGENCE_ENDPOINT"), Models.Credential, new() { IncludeImages = enrich }),
    "cu-layout" => new ContentUnderstandingExtractionClient(Cloud("AZURE_CONTENT_UNDERSTANDING_ENDPOINT"), Models.Credential, new() { AnalyzerId = "prebuilt-layout" }),
    "cu-document" => new ContentUnderstandingExtractionClient(Cloud("AZURE_CONTENT_UNDERSTANDING_ENDPOINT"), Models.Credential),
    "mistral" => new MistralDocumentExtractionClient(Cloud("AZURE_MISTRAL_OCR_URI"), Models.Credential,
        Environment.GetEnvironmentVariable("AZURE_MISTRAL_OCR_MODEL") ?? "mistral-ocr-4-0"),
    _ => throw new ArgumentOutOfRangeException(nameof(name)),
};

static Uri Cloud(string env) => new(Environment.GetEnvironmentVariable(env) ?? throw new InvalidOperationException($"Set {env}."));

static IEnumerable<ExtractionDocumentElement> All(ExtractionDocument document)
{
    foreach (var section in document.Sections)
    {
        foreach (var e in Walk(section)) yield return e;
    }

    static IEnumerable<ExtractionDocumentElement> Walk(ExtractionDocumentElement element)
    {
        yield return element;
        IEnumerable<ExtractionDocumentElement> children = element switch
        {
            ExtractionDocumentSection s => s.Elements,
            ExtractionDocumentTableElement t => t.Cells.Select(c => c?.Content).OfType<ExtractionDocumentElement>().Distinct(),
            _ => [],
        };
        foreach (var child in children)
        {
            foreach (var e in Walk(child)) yield return e;
        }
    }
}

static async Task<(string Text, List<IngestionChunk> Chunks, string Note)> ChunkWithFallbackAsync(
    Func<IngestionChunkerOptions, IngestionChunker> create, IngestionDocument document, Tokenizer tokenizer)
{
    foreach (int budget in new[] { 256, 2048, 32768 })
    {
        try
        {
            var (text, chunks) = await ChunkAsync(create(new(tokenizer) { MaxTokensPerChunk = budget }), document);
            return (text, chunks, budget == 256 ? "" : $" (throws@256, ok@{budget})");
        }
        catch (InvalidOperationException)
        {
            // The chunker refuses when heading context plus one element exceeds the budget; retry larger and flag it.
        }
    }

    return ("", [], " (throws@32768)");
}

static async Task<(string Text, List<IngestionChunk> Chunks)> ChunkAsync(IngestionChunker chunker, IngestionDocument document)
{
    var chunks = new List<IngestionChunk>();
    await foreach (var chunk in chunker.ProcessAsync(document))
    {
        chunks.Add(chunk);
    }

    return (string.Join("\n", chunks.Select(ChunkText)), chunks);
}

static string ChunkText(IngestionChunk chunk) => chunk.Content is TextContent t ? t.Text : chunk.Content.ToString() ?? "";

static string TwoLevelLoop(ExtractionDocument document)
{
    var sb = new StringBuilder();
    foreach (var section in document.Sections)
    {
        foreach (var element in section.Elements)
        {
            if (element is ExtractionDocumentTextElement { Content: TextContent text })
            {
                sb.AppendLine(text.Text);
            }
        }
    }

    return sb.ToString();
}

// Same ground truth and tokenizer as the samples' validation/parsebench/probe.cs, so numbers are comparable.
static HashSet<string> GroundTruthTokens(string path)
{
    var tokens = new HashSet<string>();
    var root = JsonNode.Parse(File.ReadAllText(path))!;
    if (root["expected_markdown"]?.GetValue<string>() is { } markdown) tokens.UnionWith(Tokens(markdown));
    if (root["test_rules"] is JsonArray rules) Collect(rules, null);
    return tokens;

    void Collect(JsonNode? node, string? key)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var (k, v) in obj) Collect(v, k);
                break;
            case JsonArray array:
                foreach (var item in array) Collect(item, key);
                break;
            case JsonValue value when value.TryGetValue(out string? s) && key is not ("type" or "id" or "tags" or "rule_id" or "page"):
                tokens.UnionWith(Tokens(s));
                break;
        }
    }
}

static HashSet<string> Tokens(string text)
{
    text = Regex.Replace(text, "<[^>]+>", " ");
    return Regex.Matches(text.ToLowerInvariant(), @"\p{IsCJKUnifiedIdeographs}|[\p{L}\p{N}-[\p{IsCJKUnifiedIdeographs}]]+")
        .Select(m => m.Value)
        .Where(t => t.Length >= 2 || char.IsDigit(t[0]) || t[0] >= '\u4e00')
        .ToHashSet();
}

static double Recall(string text, HashSet<string> truth) => truth.Count == 0 ? 1 : (double)Tokens(text).Count(truth.Contains) / truth.Count;
static long Words(string text) => Regex.Matches(text, @"\S+").Count;
static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..8];
static string Short(string id) => id.Length > 40 ? id[..40] : id;
static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
