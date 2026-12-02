// S3: image projection. How should caption (AlternativeText) and OCR (Text) of an image element reach the chunk?
//   P0: current GetSemanticContent: AlternativeText ?? Text (caption wins when the enricher ran)
//   P1: caption + "\n\n" + OCR
//   P2: OCR ?? caption
//   P3: image removed from the body; one dedicated chunk per image with caption + OCR
//   P4: caption in the chunk; OCR only in chunk metadata (not embedded)
// Baseline "author": what MarkdownReader gives today with no enricher and no OCR (the Markdown alt text).
// Captions come from ImageAlternativeTextEnricher; OCR from a vision model with a transcription prompt.
// Model outputs are cached in model-outputs.json so reruns are deterministic; delete it to regenerate.
//   SPIKE_OLLAMA=1 ./run.ps1 s3-images/s3.cs -Variant v7904
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.Markdig@$(Medi)
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property NoWarn=$(NoWarn);MEDI001;EXTEXP0019;MEDE0001;MEAI001;IL2026;IL3050
#:property DefineConstants=$(DefineConstants);VARIANT_$(Variant.ToUpperInvariant())

using System.Numerics.Tensors;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DataIngestion;
using Microsoft.Extensions.Documents;
using Microsoft.ML.Tokenizers;
using SpikeKit;

const int Budget = 256;
string variant = Environment.GetEnvironmentVariable("SPIKE_VARIANT") ?? "v7904";
string here = Path.GetDirectoryName(Here())!;
string docsDir = Path.Combine(here, "..", "corpus", "docs");
string imagesDir = Path.Combine(here, "..", "corpus", "images");
var tokenizer = TiktokenTokenizer.CreateForModel("gpt-4o");

// Ground truth text rendered into each image (used only to score OCR quality).
var images = new (string File, string AuthorAlt, string Truth)[]
{
    ("route-map.png", "Route map showing the three Harbor Line routes and step-free piers",
        "Harbor Line route map Gull Island (11 steps at low tide) H2 Lantern Point (step-free) H1 Old Quay (step-free) H3 express Saltmarsh (step-free)"),
    ("pier-facilities.png", "Table of pier facilities",
        "Harbor Line pier facilities Pier Bike racks Toilets Kiosk Old Quay 24 Yes Driftwood Cafe Lantern Point 8 Yes None Gull Island 0 No Kelp Kiosk Saltmarsh 12 No None Bike racks are free. Kiosks open 07:00 to 19:00."),
};

var outputs = await LoadOrGenerateOutputs();

// Questions. Body: the shared golden set. Figure: answers exist only as pixels. Caption: find the image by what it shows.
var questions = new List<Question>();
foreach (var line in File.ReadLines(Path.Combine(here, "..", "corpus", "golden.jsonl")))
{
    using var j = JsonDocument.Parse(line);
    var r = j.RootElement;
    questions.Add(new("body", r.GetProperty("id").GetString()!, r.GetProperty("question").GetString()!,
        r.GetProperty("must").EnumerateArray().Select(e => e.GetString()!).ToArray(), null));
}

questions.AddRange(
[
    new("figure", "f1", "How many bike racks are there at Old Quay pier?", ["24"], null),
    new("figure", "f2", "What is the kiosk at Gull Island pier called?", ["Kelp Kiosk"], null),
    new("figure", "f3", "Which pier has the Driftwood Cafe?", ["Driftwood"], null),
    new("figure", "f4", "What time do the pier kiosks open?", ["07:00"], null),
    new("figure", "f5", "How many steps does Gull Island pier have at low tide? Give the number.", ["11"], null),
    new("caption", "c1", "Is there a map of the ferry routes?", [], "route-map.png"),
    new("caption", "c2", "Which piers have bike parking or toilets?", [], "pier-facilities.png"),
    new("caption", "c3", "Diagram of the lines connecting the piers", [], "route-map.png"),
]);

using var embedder = Models.Embedder();
var queryVectors = await Embed(questions.Select(q => "search_query: " + q.Text));

var projections = new[] { "author", "P0", "P1", "P2", "P3", "P4" };
var summary = new List<object?[]>();
var perQuestion = new Dictionary<string, List<string>>();
foreach (var p in projections)
{
    var chunks = await BuildChunks(p);
    var vectors = await Embed(chunks.Select(c => "search_document: " + c.Text));
    var hits = new List<(Question Q, int Rank)>();
    for (int qi = 0; qi < questions.Count; qi++)
    {
        var ranked = Enumerable.Range(0, chunks.Count)
            .OrderByDescending(i => TensorPrimitives.CosineSimilarity(queryVectors[qi], vectors[i]))
            .ToList();
        int rank = ranked.FindIndex(i => Satisfies(questions[qi], chunks[i])) + 1;
        hits.Add((questions[qi], rank));
        (perQuestion.TryGetValue(questions[qi].Id, out var l) ? l : perQuestion[questions[qi].Id] = []).Add(rank == 0 ? "-" : rank.ToString());
    }

    string Bucket(string b)
    {
        var bh = hits.Where(h => h.Q.Bucket == b).ToList();
        double recall = 100.0 * bh.Count(h => h.Rank is > 0 and <= 5) / bh.Count;
        double mrr = bh.Average(h => h.Rank is > 0 and <= 10 ? 1.0 / h.Rank : 0);
        return $"{recall:0.0}% / {mrr:0.00}";
    }

    int[] tokens = chunks.Select(c => tokenizer.CountTokens(c.Text)).ToArray();
    summary.Add([p, Bucket("body"), Bucket("figure"), Bucket("caption"), chunks.Count, $"{tokens.Average():0}", tokens.Count(t => t > Budget)]);
}

var report = new Report($"S3 image projection: {variant}")
    .Line($"Embeddings: {Models.EmbeddingModel}. Vision: {outputs.VisionModel}. HeaderChunker, MaxTokensPerChunk={Budget}. Cells: recall@5 / MRR@10.")
    .Line("P4 answerability counts the OCR metadata of a retrieved chunk as visible to the model; retrieval itself only sees the chunk text.")
    .Line("")
    .Table(["Projection", "Body (12)", "Figure-OCR (5)", "Caption (3)", "Chunks", "Avg tokens", $"> {Budget}"], summary)
    .Line("")
    .Line("## Rank of first satisfying chunk per question (- = not in results)")
    .Line("")
    .Table(["Id", "Bucket", .. projections], questions.Select(q => new object?[] { q.Id, q.Bucket }.Concat(perQuestion[q.Id]).ToArray()))
    .Line("")
    .Line("## Model outputs")
    .Line("");

foreach (var (file, _, truth) in images)
{
    var o = outputs.Images[file];
    var truthWords = Words(truth);
    var ocrWords = Words(o.Ocr ?? "");
    double ocrRecall = 100.0 * truthWords.Count(ocrWords.Contains) / truthWords.Count;
    var body = Words(File.ReadAllText(Path.Combine(docsDir, "accessibility.md")) + File.ReadAllText(Path.Combine(docsDir, "schedule.md")));
    double dup = ocrWords.Count == 0 ? 0 : 100.0 * ocrWords.Count(body.Contains) / ocrWords.Count;
    report.Line($"### {file}").Line("")
        .Line($"- Caption ({o.CaptionSource}): {Flat(o.Caption)}")
        .Line($"- OCR: {Flat(o.Ocr)}")
        .Line($"- OCR word recall vs rendered text: {ocrRecall:0.0}%")
        .Line($"- Duplicate-text rate (OCR words already in accessibility.md + schedule.md): {dup:0.0}%")
        .Line("");
}

report.Write(Path.Combine(here, $"results-{variant}.md"));

async Task<List<Chunk>> BuildChunks(string projection)
{
    var chunker = new HeaderChunker(new IngestionChunkerOptions(tokenizer) { MaxTokensPerChunk = Budget });
    var result = new List<Chunk>();
    foreach (var file in Directory.GetFiles(docsDir, "*.md").Order())
    {
        var document = await new MarkdownReader().ReadAsync(new FileInfo(file));
        var extras = new List<Chunk>();
        if (Path.GetFileName(file) == "accessibility.md")
        {
            var (section, index, routeMap) = FindImage(document, "route-map.png");
            var facilities = new ExtractionDocumentImageElement { Source = new Uri("../images/pier-facilities.png", UriKind.Relative) };
            section.Elements.Insert(index + 1, facilities);
            foreach (var (element, name) in new[] { (routeMap, "route-map.png"), (facilities, "pier-facilities.png") })
            {
                var o = outputs.Images[name];
                string author = images.Single(i => i.File == name).AuthorAlt;
                string both = $"{o.Caption}\n\n{o.Ocr}";
                (element.AlternativeText, element.Text) = projection switch
                {
                    "author" => (author, null),
                    "P0" or "P4" => (o.Caption, o.Ocr),
                    "P1" => (both, null),
                    "P2" => (null, string.IsNullOrEmpty(o.Ocr) ? o.Caption : o.Ocr),
                    "P3" => (null, null),
                    _ => throw new InvalidOperationException(projection),
                };

                if (projection == "P3")
                {
                    _ = section.Elements.Remove(element);
                    extras.Add(new($"![{both}]({element.Source})", null));
                }
            }
        }

        await foreach (var chunk in chunker.ProcessAsync(document))
        {
            string text = (chunk.Content as TextContent)?.Text ?? "";
            string? hidden = null;
            if (projection == "P4")
            {
                hidden = string.Join("\n", chunk.SourceElements.OfType<ExtractionDocumentImageElement>().Select(i => i.Text));
            }

            result.Add(new(text, hidden));
        }

        result.AddRange(extras);
    }

    return result;
}

static (ExtractionDocumentSection Section, int Index, ExtractionDocumentImageElement Image) FindImage(IngestionDocument document, string name)
{
    foreach (var root in document.Sections)
    {
        if (Find(root) is { } found)
        {
            return found;
        }
    }

    throw new InvalidOperationException($"MarkdownReader produced no image element for {name}.");

    (ExtractionDocumentSection, int, ExtractionDocumentImageElement)? Find(ExtractionDocumentSection section)
    {
        for (int i = 0; i < section.Elements.Count; i++)
        {
            switch (section.Elements[i])
            {
                case ExtractionDocumentImageElement img when img.Source?.OriginalString.EndsWith(name, StringComparison.Ordinal) == true:
                    return (section, i, img);
                case ExtractionDocumentSection nested when Find(nested) is { } inner:
                    return inner;
            }
        }

        return null;
    }
}

static bool Satisfies(Question q, Chunk c)
{
    if (q.Image is not null)
    {
        return c.Text.Contains(q.Image, StringComparison.Ordinal);
    }

    string visible = c.Hidden is null ? c.Text : c.Text + "\n" + c.Hidden;
    return q.Must.All(m => visible.Contains(m, StringComparison.OrdinalIgnoreCase));
}

async Task<List<float[]>> Embed(IEnumerable<string> texts)
{
    var result = await embedder.GenerateAsync(texts.ToList());
    return result.Select(e => e.Vector.ToArray()).ToList();
}

async Task<Outputs> LoadOrGenerateOutputs()
{
    string cache = Path.Combine(here, "model-outputs.json");
    var json = new JsonSerializerOptions { WriteIndented = true };
    if (File.Exists(cache))
    {
        return JsonSerializer.Deserialize<Outputs>(File.ReadAllText(cache))!;
    }

    if (Environment.GetEnvironmentVariable("SPIKE_OLLAMA") != "1")
    {
        throw new InvalidOperationException("No cached model outputs; set SPIKE_OLLAMA=1 to generate them.");
    }

    using var vision = Models.Chat(Models.VisionModel);
    var result = new Outputs(Models.VisionModel, []);

    // Captions through the real enricher, batched as shipped (BatchSize 20); fall back to one image per call.
    var captions = await Enrich(vision, batchSize: 20);
    string source = "ImageAlternativeTextEnricher, batched";
    if (captions.Any(string.IsNullOrEmpty))
    {
        captions = await Enrich(vision, batchSize: 1);
        source = "ImageAlternativeTextEnricher, BatchSize=1 (batched call returned no usable result)";
    }

    for (int i = 0; i < images.Length; i++)
    {
        var bytes = File.ReadAllBytes(Path.Combine(imagesDir, images[i].File));
        if (string.IsNullOrEmpty(captions[i]))
        {
            // The enricher discarded the result (see probe-enricher.cs); use its prompt in a plain per-image call.
            var caption = await vision.GetResponseAsync(
                [new ChatMessage(ChatRole.System, "Write a detailed alternative text for the image with fewer than 50 words."),
                 new ChatMessage(ChatRole.User, [new DataContent(bytes, "image/png")])],
                new ChatOptions { Temperature = 0 });
            captions[i] = caption.Text.Trim();
            source = "direct per-image call with the enricher's prompt; ImageAlternativeTextEnricher returned nothing at BatchSize 20 and 1";
        }

        var response = await vision.GetResponseAsync(
            [new ChatMessage(ChatRole.User, [new TextContent("Transcribe all text in this image exactly as written, in reading order. Output only the text."), new DataContent(bytes, "image/png")])],
            new ChatOptions { Temperature = 0 });
        result.Images[images[i].File] = new(captions[i], string.IsNullOrEmpty(captions[i]) ? "none" : source, response.Text.Trim());
    }

    File.WriteAllText(cache, JsonSerializer.Serialize(result, json));
    return result;
}

async Task<string?[]> Enrich(IChatClient vision, int batchSize)
{
    var document = new IngestionDocument("figures");
    var section = new ExtractionDocumentSection();
    var elements = images.Select(i => new ExtractionDocumentImageElement(new DataContent(File.ReadAllBytes(Path.Combine(imagesDir, i.File)), "image/png"))).ToArray();
    section.Elements.AddRange(elements);
    document.Sections.Add(section);
    var enricher = new ImageAlternativeTextEnricher(new EnricherOptions(vision) { BatchSize = batchSize, ChatOptions = new() { Temperature = 0 } });
    try
    {
        _ = await enricher.ProcessAsync(document);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"enricher (batch {batchSize}) threw {ex.GetType().Name}: {ex.Message}");
    }

    return elements.Select(e => e.AlternativeText).ToArray();
}

static HashSet<string> Words(string text) =>
    Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{N}]+").Select(m => m.Value).ToHashSet();

static string Flat(string? s) => string.IsNullOrEmpty(s) ? "(none)" : Regex.Replace(s, @"\s+", " ").Replace("|", "\\|");

static string Here([CallerFilePath] string path = "") => path;

record Question(string Bucket, string Id, string Text, string[] Must, string? Image);

record Chunk(string Text, string? Hidden);

record ImageOutput(string? Caption, string CaptionSource, string? Ocr);

record Outputs(string VisionModel, Dictionary<string, ImageOutput> Images);
