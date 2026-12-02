// S6 probe: dump the element graph a cloud provider returns for the handbook, to explain page and region metrics.
// Usage (cloud only): SPIKE_CLOUD=1 ./run.ps1 s6-hero/probe-graph.cs -Variant v7904 -- <content-understanding|document-intelligence|mistral>
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.DocumentExtraction@$(Medi)
#:package Microsoft.Extensions.DocumentExtraction.Abstractions@$(Medi)
#:package CommunityToolkit.DocumentExtraction.AzureDocumentIntelligence@1.0.0-spike.ctk
#:package CommunityToolkit.DocumentExtraction.AzureContentUnderstanding@1.0.0-spike.ctk
#:package CommunityToolkit.DocumentExtraction.Mistral@1.0.0-spike.ctk
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property NoWarn=$(NoWarn);MEDI001;EXTEXP0019;MEDE0001;MEAI001;IL2026;IL3050;CTDE0001

using System.Runtime.CompilerServices;
using CommunityToolkit.DocumentExtraction.AzureContentUnderstanding;
using CommunityToolkit.DocumentExtraction.AzureDocumentIntelligence;
using CommunityToolkit.DocumentExtraction.Mistral;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DataIngestion;
using Microsoft.Extensions.DocumentExtraction;
using Microsoft.Extensions.Documents;
using SpikeKit;

string name = args.FirstOrDefault() ?? "content-understanding";
Uri Endpoint(string env) => new(Environment.GetEnvironmentVariable(env) ?? throw new InvalidOperationException($"Set {env}."));
DocumentExtractionClient client = name switch
{
    "document-intelligence" => new DocumentIntelligenceExtractionClient(Endpoint("AZURE_DOCUMENT_INTELLIGENCE_ENDPOINT"), Models.Credential),
    "mistral" => new MistralDocumentExtractionClient(Endpoint("AZURE_MISTRAL_OCR_URI"), Models.Credential,
        Environment.GetEnvironmentVariable("AZURE_MISTRAL_OCR_MODEL") ?? "mistral-ocr-4-0"),
    _ => new ContentUnderstandingExtractionClient(Endpoint("AZURE_CONTENT_UNDERSTANDING_ENDPOINT"), Models.Credential),
};

string pdf = Path.Combine(Path.GetDirectoryName(Here())!, "..", "corpus", "pdf", "handbook.pdf");
var document = await new DocumentExtractionReader(client).ReadAsync(new FileInfo(pdf));
Console.WriteLine($"{name}: {document.Sections.Count} top-level section(s)");
foreach (var section in document.Sections)
{
    Dump(section, 0);
}

void Dump(ExtractionDocumentElement e, int depth)
{
    var pages = e.Sources.Select(s => s.Page.PageNumber?.ToString() ?? "?").Distinct();
    int polys = e.Sources.Count(s => s.Polygon.Count > 0);
    string text = (e as ExtractionDocumentTextElement)?.Content is TextContent t ? t.Text : "";
    text = text.Replace("\n", " ");
    Console.WriteLine($"{new string(' ', depth * 2)}{e.GetType().Name} sources={e.Sources.Count} pages=[{string.Join(",", pages)}] polygons={polys} \"{text[..Math.Min(50, text.Length)]}\"");
    if (e is ExtractionDocumentSection s && depth < 3)
    {
        foreach (var child in s.Elements.Take(depth == 0 ? 12 : 4))
        {
            Dump(child, depth + 1);
        }

        if (s.Elements.Count > (depth == 0 ? 12 : 4))
        {
            Console.WriteLine($"{new string(' ', (depth + 1) * 2)}... {s.Elements.Count} elements");
        }
    }
}

static string Here([CallerFilePath] string path = "") => path;
