// S6: hero end-to-end. PDF -> DocumentExtractionReader (CommunityToolkit provider) -> HeaderChunker -> VectorStoreWriter
// with persisted page + polygon -> retrieval -> chat answer citing [p.N] -> highlighted source crop.
// Providers are swapped with one line (Provider(name)). Local providers run; cloud providers are constructed only
// (no credentials in this repo), which still proves they compile and load against the variant's abstractions.
// The CommunityToolkit packages are built against the shipped 11.0.0-preview.1 abstractions and run here against
// 11.1.0-spike.v7904, so a clean run is also the binary-compatibility check.
// Model outputs are cached in model-outputs.json; delete it and set SPIKE_OLLAMA=1 to regenerate.
//   make-handbook.cs first, then: SPIKE_OLLAMA=1 ./run.ps1 s6-hero/s6.cs -Variant v7904
// -Ctk ctk102 runs against CommunityToolkit/AI#102 and adds rows that use its PageRendering and ReplyDecoding options.
// SPIKE_RUNS=vlm,vlm-rendered limits the runs.
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.DocumentExtraction@$(Medi)
#:package Microsoft.Extensions.DocumentExtraction.Abstractions@$(Medi)
#:package CommunityToolkit.DocumentExtraction.PdfPig@$(Ctk)
#:package CommunityToolkit.DocumentExtraction.VisionLanguageModel@$(Ctk)
#:package CommunityToolkit.DocumentExtraction.AzureDocumentIntelligence@$(Ctk)
#:package CommunityToolkit.DocumentExtraction.AzureContentUnderstanding@$(Ctk)
#:package CommunityToolkit.DocumentExtraction.Mistral@$(Ctk)
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:package System.Drawing.Common@10.0.5
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property Ctk=1.0.0-spike.ctk
#:property CtkTag=ctk
#:property DefineConstants=$(DefineConstants);CTK_$(CtkTag)
#:property NoWarn=$(NoWarn);MEDI001;EXTEXP0019;MEDE0001;MEAI001;IL2026;IL3050;CTDE0001;CA1416

using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Azure.Core;
using CommunityToolkit.DocumentExtraction.AzureContentUnderstanding;
using CommunityToolkit.DocumentExtraction.AzureDocumentIntelligence;
using CommunityToolkit.DocumentExtraction.Mistral;
using CommunityToolkit.DocumentExtraction.PdfPig;
using CommunityToolkit.DocumentExtraction.VisionLanguageModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DataIngestion;
using Microsoft.Extensions.DataIngestion.Chunkers;
using Microsoft.Extensions.DocumentExtraction;
using Microsoft.Extensions.Documents;
using Microsoft.Extensions.VectorData;
using Microsoft.ML.Tokenizers;
using SpikeKit;
using UglyToad.PdfPig.DocumentLayoutAnalysis.PageSegmenter;

string variant = Environment.GetEnvironmentVariable("SPIKE_VARIANT") ?? "v7904";
string here = Path.GetDirectoryName(Here())!;
string pdfDir = Path.Combine(here, "..", "corpus", "pdf");
var tokenizer = TiktokenTokenizer.CreateForModel("gpt-4o");
var cache = new ModelCache(Path.Combine(here, "model-outputs.json"));

// Ground truth: source doc -> handbook page.
var pageOf = JsonDocument.Parse(File.ReadAllText(Path.Combine(pdfDir, "handbook-pages.json"))).RootElement
    .EnumerateArray().ToDictionary(e => e.GetProperty("doc").GetString()!, e => e.GetProperty("page").GetInt32());
var questions = File.ReadLines(Path.Combine(here, "..", "corpus", "golden.jsonl")).Select(l =>
{
    var r = JsonDocument.Parse(l).RootElement;
    return new Question(r.GetProperty("id").GetString()!, r.GetProperty("question").GetString()!,
        r.GetProperty("must").EnumerateArray().Select(e => e.GetString()!).ToArray(), pageOf[r.GetProperty("doc").GetString()!]);
}).ToList();

using var queryEmbedder = Models.Embedder();
using var chat = new CachedChatClient(Models.Chat(), cache);
using var vision = new CachedChatClient(Models.Chat(Models.VisionModel), cache);

// Binary compatibility: which abstractions assembly the toolkit providers bind to at run time.
var abstractions = typeof(DocumentExtractionClient).Assembly.GetName();
var ctkRef = typeof(PdfPigDocumentExtractionClient).Assembly.GetReferencedAssemblies().First(a => a.Name == abstractions.Name);
var report = new Report($"S6 hero end-to-end: {variant}")
    .Line($"Models: embeddings {Models.EmbeddingModel}, chat {Models.ChatModel}, vision {Models.VisionModel}. Chunkers 256 tokens. In-memory store. Top 5.")
    .Line($"Binary compatibility: toolkit providers compiled against {ctkRef.Name} {ctkRef.Version}; loaded {abstractions.Name} {abstractions.Version} from {variant}.")
    .Line("");

var pageImages = Directory.GetFiles(pdfDir, "handbook-p*.png").Order().Select(f => new FileInfo(f)).ToArray();

// Cloud providers: construct only, unless SPIKE_CLOUD=1 (Entra ID via the Azure CLI identity; endpoints from env, see spikes/local/azure.env).
bool cloud = Environment.GetEnvironmentVariable("SPIKE_CLOUD") == "1";
var construct = new List<object?[]>();
foreach (string name in new[] { "document-intelligence", "content-understanding", "mistral" })
{
    try
    {
        var client = Provider(name);
        _ = new DocumentExtractionReader(client);
        construct.Add([name, client.GetType().Name, "constructed; reader accepts it", cloud ? "ran (Entra ID), see runs below" : "needs credentials to run"]);
    }
    catch (Exception ex)
    {
        construct.Add([name, "-", $"{ex.GetType().Name}: {ex.Message}", "-"]);
    }
}

var pdf = new FileInfo(Path.Combine(pdfDir, "handbook.pdf"));
var runs = new (string Name, string Provider, string Chunker, string Label, FileInfo[] Files)[]
{
    ("pdfpig", "pdfpig", "header", "PdfPig defaults + HeaderChunker", [pdf]),
    ("pdfpig-roles", "pdfpig-roles", "header", "PdfPig + font-size roleResolver + HeaderChunker", [pdf]),
    ("pdfpig-section", "pdfpig", "section", "PdfPig defaults + SectionChunker", [pdf]),
    ("docstrum-section", "docstrum", "section", "PdfPig Docstrum blocks + SectionChunker", [pdf]),
    ("docstrum-roles", "docstrum-roles", "header", "PdfPig Docstrum blocks + font-size roleResolver + HeaderChunker", [pdf]),
    ("vlm", "vlm", "header", $"VLM ({Models.VisionModel}) on page images + HeaderChunker", pageImages),
    ("vlm-structured", "vlm-structured", "header", $"VLM ({Models.VisionModel}, structured output) on page images", pageImages),
#if CTK_ctk102
    ("vlm-rendered", "vlm-rendered", "header", $"VLM ({Models.VisionModel}) on the PDF, rendered page by page (#102 PageRendering)", [pdf]),
    ("vlm-rendered-md", "vlm-rendered-md", "header", $"VLM ({Models.VisionModel}), PageRendering + Markdown ReplyDecoding (#102)", [pdf]),
    ("vlm-rendered-structured", "vlm-rendered-structured", "header", $"VLM ({Models.VisionModel}, structured output), PageRendering (#102)", [pdf]),
#endif
};
if (cloud)
{
    runs =
    [
        .. runs,
        ("di", "document-intelligence", "header", "Azure Document Intelligence (prebuilt-layout) + HeaderChunker", [pdf]),
        ("di-section", "document-intelligence", "section", "Azure Document Intelligence (prebuilt-layout) + SectionChunker", [pdf]),
        ("cu", "content-understanding", "header", "Azure Content Understanding (prebuilt-document) + HeaderChunker", [pdf]),
        ("cu-section", "content-understanding", "section", "Azure Content Understanding (prebuilt-document) + SectionChunker", [pdf]),
        ("cu-layout", "content-understanding-layout", "header", "Azure Content Understanding (prebuilt-layout) + HeaderChunker", [pdf]),
        ("cu-layout-section", "content-understanding-layout", "section", "Azure Content Understanding (prebuilt-layout) + SectionChunker", [pdf]),
        ("mistral", "mistral", "header", "Mistral OCR (Foundry) + HeaderChunker", [pdf]),
        ("mistral-section", "mistral", "section", "Mistral OCR (Foundry) + SectionChunker", [pdf]),
    ];
}

var summary = new List<object?[]>();
var details = new StringBuilder();
string ctk = Environment.GetEnvironmentVariable("SPIKE_CTK") ?? "ctk";
if (Environment.GetEnvironmentVariable("SPIKE_RUNS") is { Length: > 0 } only)
{
    runs = [.. runs.Where(r => only.Split(',').Contains(r.Name))];
}

foreach (var (name, provider, chunkerKind, label, files) in runs)
{
    // ---- the hero: one line picks the provider; the rest is unchanged ----
    var reader = new DocumentExtractionReader(Provider(provider));
    var store = Stores.InMemory(new ContentEmbedder(new PrefixEmbedder(Models.Embedder(), "search_document: ")));
    var collection = store.GetIngestionRecordCollection<CitedRecord>($"s6{name}", Models.EmbeddingDimensions);
    var chunkerOptions = new IngestionChunkerOptions(tokenizer) { MaxTokensPerChunk = 256 };
    IngestionChunker chunker = chunkerKind == "section" ? new SectionChunker(chunkerOptions) : new HeaderChunker(chunkerOptions);
    using var pipeline = new IngestionPipeline(reader, chunker, new CitedWriter(collection));

    var failures = new List<string>();
    await foreach (var result in pipeline.ProcessAsync(files))
    {
        if (!result.Succeeded) failures.Add($"{Path.GetFileName(result.DocumentId)}: {result.Exception!.GetType().Name}: {result.Exception.Message}");
    }

    await collection.EnsureCollectionExistsAsync();
    Console.WriteLine($"{name}: ingested, {failures.Count} failures {string.Join("; ", failures)}");
    var records = await collection.GetAsync(_ => true, 1000).ToListAsync();
    int withPage = records.Count(r => r.Page is not null);
    int multiPage = records.Count(r => r.Pages?.Contains(',') == true);
    int withRegions = records.Count(r => r.Regions is not null);

    // Retrieval and cited answers.
    int recall = 0, firstPageRight = 0, pagesInclude = 0, located = 0, answerRight = 0, citeRight = 0, citeAny = 0;
    details.AppendLine($"### {name}").AppendLine();
    if (failures.Count > 0) details.AppendLine("Failures: " + string.Join("; ", failures)).AppendLine();
    var rows = new List<object?[]>();
    foreach (var q in questions)
    {
        var vector = (await queryEmbedder.GenerateAsync(["search_query: " + q.Text]))[0].Vector;
        var hits = await collection.SearchAsync(vector, 5).Select(h => h.Record).ToListAsync();
        var first = hits.FirstOrDefault(h => q.Must.All(m => Text(h).Contains(m, StringComparison.OrdinalIgnoreCase)));
        if (first is not null) recall++;
        int? found = first?.Page ?? PageFromName(first?.DocumentId);
        if (found == q.Page) firstPageRight++;
        if (first is not null && PagesOf(first).Contains(q.Page)) pagesInclude++;
        var region = first?.Regions is { } rj
            ? JsonSerializer.Deserialize<Region[]>(rj)!.FirstOrDefault(r => r.P == q.Page && r.T.Contains(q.Must[0], StringComparison.OrdinalIgnoreCase))
            : null;
        if (region is not null) located++;
        if (q.Id == "q6" && region is not null)
        {
            bool localGeometry = !runs.Any(r => r.Name == name && r.Provider is "document-intelligence" or "content-understanding" or "content-understanding-layout" or "mistral");
            details.AppendLine(localGeometry
                ? $"q6 answer block on p.{region.P}, box [{string.Join(", ", region.B)}]: `{Highlight(region, $"highlight-{name}.png")}`."
                : $"q6 answer block on p.{region.P}, box [{string.Join(", ", region.B)}] (provider units; not rendered).").AppendLine();
        }

        string sources = string.Join("\n\n", hits.Select(h => $"{Label(h)} {Text(h)}"));
        var answer = await chat.GetResponseAsync(
            [new(ChatRole.System, "Answer the question using only the sources. Each source starts with its page as [p.N]. End the answer with the page citation(s) you used, written as [p.N]. If the sources do not contain the answer, say so."),
             new(ChatRole.User, $"Sources:\n{sources}\n\nQuestion: {q.Text}")],
            new ChatOptions { Temperature = 0 });
        string text = answer.Text.Trim();
        bool ok = q.Must.All(m => text.Contains(m, StringComparison.OrdinalIgnoreCase));
        var cited = Regex.Matches(text, @"\[p\.(\d+)\]").Select(m => int.Parse(m.Groups[1].Value)).ToHashSet();
        if (ok) answerRight++;
        if (cited.Count > 0) citeAny++;
        if (cited.Contains(q.Page)) citeRight++;
        rows.Add([q.Id, first is null ? "miss" : "hit", first is null ? "-" : Label(first), q.Page, region is null ? "-" : "yes", ok ? "yes" : "no", cited.Count == 0 ? "-" : string.Join(",", cited.Order()), Flat(text)]);
    }

    details.AppendLine(Report.Redact(Markdown(["Id", "Retrieved", "Hit pages", "Truth", "Block located", "Answer ok", "Cited", "Answer"], rows))).AppendLine();
    if (records.FirstOrDefault(r => r.Regions is not null) is { } sample)
    {
        details.AppendLine($"Sample persisted record: DocumentId `{Path.GetFileName(sample.DocumentId)}`, Page `{sample.Page}`, Pages `{sample.Pages}`, Regions `{Flat(sample.Regions![..Math.Min(160, sample.Regions!.Length)])}...`.").AppendLine();
    }

    int n = questions.Count;
    summary.Add([label, failures.Count == 0 ? "ok" : $"{failures.Count}/{files.Length} failed", records.Count,
        Pct(withPage, records.Count), Pct(multiPage, records.Count), Pct(withRegions, records.Count),
        Pct(recall, n), Pct(firstPageRight, n), Pct(pagesInclude, n), Pct(located, n), Pct(answerRight, n), Pct(citeAny, n), Pct(citeRight, n)]);
}

report.Table(["Run", "Ingest", "Records", "Page on record", "Spans pages", "Regions on record", "Recall@5", "First page right", "Pages include truth", "Block located", "Answer correct", "Cites a page", "Cites right page"], summary)
    .Line("")
    .Line("First page right = the first satisfying hit's first persisted page (or, when the record has none, the page parsed from the image file name, which is application knowledge, not provider output).")
    .Line("Block located = that hit has a persisted region on the right page whose text contains the answer, so the UI can highlight it.")
    .Line("")
    .Line(cloud ? "## Cloud providers" : "## Cloud providers (construct only)")
    .Line("")
    .Table(["Provider", "Type", "Result", "Run"], construct)
    .Line("")
    .Line("## Per question")
    .Line("")
    .Line(details.ToString().TrimEnd());
string suffix = (ctk == "ctk" ? "" : $"-{ctk}") + (cloud ? "-cloud" : "") + (Environment.GetEnvironmentVariable("SPIKE_RUNS") is { Length: > 0 } ? "-subset" : "");
string resultsPath = Path.Combine(here, $"results-{variant}{suffix}.md");
File.Delete(resultsPath);
report.Write(resultsPath);
cache.Save();
Console.WriteLine(File.ReadAllText(resultsPath));

DocumentExtractionClient Provider(string name) => name switch
{
    "pdfpig" => new PdfPigDocumentExtractionClient(),
    "pdfpig-roles" => new PdfPigDocumentExtractionClient(roleResolver: FontRole),
    "docstrum" => new PdfPigDocumentExtractionClient(DocstrumBoundingBoxes.Instance),
    "docstrum-roles" => new PdfPigDocumentExtractionClient(DocstrumBoundingBoxes.Instance, roleResolver: FontRole),
    "vlm" => new VisionLanguageModelDocumentExtractionClient(vision),
    "vlm-structured" => new VisionLanguageModelDocumentExtractionClient(vision, new() { UseStructuredOutput = true }),
#if CTK_ctk102
    "vlm-rendered" => new VisionLanguageModelDocumentExtractionClient(vision, new() { PageRendering = new(RenderPages) }),
    "vlm-rendered-md" => new VisionLanguageModelDocumentExtractionClient(vision, new() { PageRendering = new(RenderPages), ReplyDecoding = new(new MarkdownDecoder()) }),
    "vlm-rendered-structured" => new VisionLanguageModelDocumentExtractionClient(vision, new() { PageRendering = new(RenderPages), UseStructuredOutput = true }),
#endif
    "content-understanding-layout" => new ContentUnderstandingExtractionClient(CloudUri("AZURE_CONTENT_UNDERSTANDING_ENDPOINT"), CloudCredential(), new() { AnalyzerId = "prebuilt-layout" }),
    "document-intelligence" => new DocumentIntelligenceExtractionClient(CloudUri("AZURE_DOCUMENT_INTELLIGENCE_ENDPOINT"), CloudCredential()),
    "content-understanding" => new ContentUnderstandingExtractionClient(CloudUri("AZURE_CONTENT_UNDERSTANDING_ENDPOINT"), CloudCredential()),
    "mistral" => new MistralDocumentExtractionClient(CloudUri("AZURE_MISTRAL_OCR_URI"), CloudCredential(),
        Environment.GetEnvironmentVariable("AZURE_MISTRAL_OCR_MODEL") ?? "mistral-ocr-4-0"),
    _ => throw new ArgumentOutOfRangeException(nameof(name)),
};

Uri CloudUri(string env) => cloud ? new Uri(Environment.GetEnvironmentVariable(env) ?? throw new InvalidOperationException($"Set {env}.")) : new Uri("https://example.invalid/");

TokenCredential CloudCredential() => cloud ? Models.Credential : new StubCredential();

#if CTK_ctk102
// The application's page renderer for #102's PageRendering. It yields the page images make-handbook.cs rendered from
// handbook.pdf (the same pixels the "vlm" row sends), each with the page number it came from.
async IAsyncEnumerable<RenderedPage> RenderPages(Stream document, string identifier, [EnumeratorCancellation] CancellationToken cancellationToken)
{
    await Task.Yield();
    foreach (var image in pageImages)
    {
        int number = PageFromName(image.FullName)!.Value;
        yield return new RenderedPage(new DataContent(File.ReadAllBytes(image.FullName), "image/png"), new ExtractionDocumentSourcePage($"{identifier}#page={number}", number));
    }
}
#endif

string Highlight(Region region, string fileName)
{
    var box = region.B; // left, bottom, right, top in PDF points, bottom-left origin
    const int Scale = 2;
    const double PageH = 842;
    using var page = new Bitmap(Path.Combine(pdfDir, $"handbook-p{region.P}.png"));
    using (var g = Graphics.FromImage(page))
    using (var pen = new Pen(Color.FromArgb(220, 255, 140, 0), 4))
    using (var fill = new SolidBrush(Color.FromArgb(60, 255, 200, 0)))
    {
        var rect = new RectangleF((float)(box[0] * Scale) - 6, (float)((PageH - box[3]) * Scale) - 6,
            (float)((box[2] - box[0]) * Scale) + 12, (float)((box[3] - box[1]) * Scale) + 12);
        g.FillRectangle(fill, rect);
        g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
    }

    string path = Path.Combine(here, fileName);
    page.Save(path, ImageFormat.Png);
    return fileName;
}

static string? FontRole(UglyToad.PdfPig.DocumentLayoutAnalysis.TextBlock block) =>
    block.TextLines.SelectMany(l => l.Words).SelectMany(w => w.Letters).Select(l => l.PointSize).DefaultIfEmpty(0).Max() switch
    {
        >= 17 => "title",
        >= 13 => "sectionheading",
        _ => null,
    };

static int? PageFromName(string? id) => id is not null && Regex.Match(id, @"-p(\d+)\.png$") is { Success: true } m ? int.Parse(m.Groups[1].Value) : null;

static string Text(CitedRecord r) => (r.Content as TextContent)?.Text ?? "";

static int[] PagesOf(CitedRecord r) => r.Pages?.Split(',').Select(int.Parse).ToArray() ?? (PageFromName(r.DocumentId) is int p ? [p] : []);

static string Label(CitedRecord r) => r.Pages is null ? "[p.?]" : string.Join(" ", PagesOf(r).Select(p => $"[p.{p}]"));

static string Pct(int a, int b) => b == 0 ? "-" : $"{100.0 * a / b:0}%";

static string Flat(string s) => Regex.Replace(s, @"\s+", " ").Replace("|", "\\|");

static string Markdown(string[] headers, List<object?[]> rows) =>
    $"| {string.Join(" | ", headers)} |\n|{string.Concat(headers.Select(_ => "---|"))}\n" +
    string.Join("\n", rows.Select(r => $"| {string.Join(" | ", r)} |"));

static string Here([CallerFilePath] string path = "") => path;

record Question(string Id, string Text, string[] Must, int Page);

/// <summary>One source block: page, box (left, bottom, right, top) and the block's text, for highlighting.</summary>
record Region(int P, double[] B, string T);

/// <summary>The application's record: the default chunk fields plus durable citation data.</summary>
sealed class CitedRecord : IngestionChunkVectorRecord
{
    [VectorStoreData] public int? Page { get; set; }
    [VectorStoreData] public string? Pages { get; set; }
    [VectorStoreData] public string? Regions { get; set; }
}

/// <summary>Persists where each chunk came from, using the source references the provider attached to its elements.</summary>
sealed class CitedWriter(VectorStoreCollection<Guid, CitedRecord> collection) : VectorStoreWriter<CitedRecord>(collection)
{
    protected override CitedRecord CreateRecord(IngestionChunk chunk)
    {
        var record = base.CreateRecord(chunk);
        // SourceElements also carries context containers (heading context, enclosing sections); expanding a section
        // would pull in every page it spans, so only the leaf elements the chunk actually contains are used.
        var elements = chunk.SourceElements.Where(e => e is not ExtractionDocumentSection).ToList();
        var pages = elements.SelectMany(e => e.Sources).Select(s => s.Page.PageNumber).OfType<int>().Distinct().Order().ToList();
        record.Page = pages.Count > 0 ? pages[0] : null;
        record.Pages = pages.Count > 0 ? string.Join(",", pages) : null;
        var regions = (
            from e in elements.OfType<ExtractionDocumentTextElement>()
            from s in e.Sources
            where s.Page.PageNumber is not null && s.Polygon.Count > 0
            select new Region(s.Page.PageNumber!.Value,
                [.. new[] { s.Polygon.Min(p => p.X), s.Polygon.Min(p => p.Y), s.Polygon.Max(p => p.X), s.Polygon.Max(p => p.Y) }.Select(v => Math.Round(v, 1))],
                (e.Content as TextContent)?.Text ?? "")).ToList();
        record.Regions = regions.Count > 0 ? JsonSerializer.Serialize(regions) : null;
        return record;
    }
}

sealed class PrefixEmbedder(IEmbeddingGenerator<string, Embedding<float>> inner, string prefix)
    : DelegatingEmbeddingGenerator<string, Embedding<float>>(inner)
{
    public override Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default) =>
        base.GenerateAsync(values.Select(v => prefix + v), options, cancellationToken);
}

sealed class StubCredential : TokenCredential
{
    public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) => throw new InvalidOperationException("Spike stub: no credentials.");
    public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken) => throw new InvalidOperationException("Spike stub: no credentials.");
}

/// <summary>Caches chat and vision responses by a hash of the request, so reruns are deterministic.</summary>
sealed class ModelCache(string path)
{
    readonly Dictionary<string, string> _entries = File.Exists(path) ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))! : [];

    public async Task<string> GetOrAdd(string kind, string request, Func<Task<string>> create)
    {
        string key = kind + ":" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request)))[..16];
        if (_entries.TryGetValue(key, out var hit)) return hit;
        if (Environment.GetEnvironmentVariable("SPIKE_OLLAMA") != "1") throw new InvalidOperationException($"Cache miss for {kind}; set SPIKE_OLLAMA=1.");
        _entries[key] = await create();
        Save();
        return _entries[key];
    }

    public void Save() =>
        File.WriteAllText(path, JsonSerializer.Serialize(new SortedDictionary<string, string>(_entries), new JsonSerializerOptions { WriteIndented = true }));
}

sealed class CachedChatClient(IChatClient inner, ModelCache cache) : DelegatingChatClient(inner)
{
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var list = messages.ToList();
        var request = new StringBuilder(options?.ResponseFormat is ChatResponseFormatJson ? "json\n" : "text\n");
        foreach (var m in list)
        {
            request.Append(m.Role).Append(':');
            foreach (var c in m.Contents)
            {
                request.Append(c switch
                {
                    TextContent t => t.Text,
                    DataContent d => d.MediaType + Convert.ToHexString(SHA256.HashData(d.Data.Span)),
                    _ => c.GetType().Name,
                });
            }
            request.Append('\n');
        }

        string text = await cache.GetOrAdd("chat", request.ToString(), async () => (await base.GetResponseAsync(list, options, cancellationToken)).Text);
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, text));
    }
}

/// <summary>
/// Minimal Markdown reply decoder for #102's ReplyDecoding (no shipped DocumentExtractionClient decodes Markdown yet):
/// ATX headings become heading elements; other blank-line-separated blocks (paragraphs, lists, tables) become text.
/// </summary>
sealed class MarkdownDecoder : DocumentExtractionClient
{
    public override async Task<ExtractionDocument> ExtractAsync(Stream document, string identifier, string mediaType, DocumentExtractionOptions? options = null, CancellationToken cancellationToken = default)
    {
        string text = await new StreamReader(document).ReadToEndAsync(cancellationToken);
        text = Regex.Replace(text, @"^\s*```(?:markdown|md)?\s*\n|\n\s*```\s*$", "");
        var output = new ExtractionDocument(identifier);
        var section = new ExtractionDocumentSection();
        output.Sections.Add(section);
        var block = new StringBuilder();
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (Regex.Match(line, @"^(#{1,6})\s+(.+?)\s*#*\s*$") is { Success: true } heading)
            {
                Flush();
                section.Elements.Add(new ExtractionDocumentTextElement(new TextContent(heading.Groups[2].Value), "heading") { HeadingLevel = heading.Groups[1].Length });
            }
            else if (string.IsNullOrWhiteSpace(line))
            {
                Flush();
            }
            else
            {
                block.AppendLine(line);
            }
        }

        Flush();
        return output;

        void Flush()
        {
            if (block.Length > 0)
            {
                section.Elements.Add(new ExtractionDocumentTextElement(new TextContent(block.ToString().TrimEnd())));
                block.Clear();
            }
        }
    }
}
