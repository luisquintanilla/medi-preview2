// S2 consumer: DocumentExtractionReader with the built-in plain-text client (v7904 only).
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.Markdig@$(Medi)
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);VARIANT_$(Variant.ToUpperInvariant())
#:package Microsoft.Extensions.DataIngestion.DocumentExtraction@$(Medi)

using Microsoft.Extensions.AI;
using Microsoft.Extensions.DataIngestion;
using Microsoft.Extensions.DocumentExtraction;
using Microsoft.Extensions.Documents;

// No built-in client ships; this is the minimal one a user must write (adapted from the package README).
using var client = new TextClient();
var reader = new DocumentExtractionReader(client);
var document = await reader.ReadAsync(new FileInfo("doc.txt"));
Console.WriteLine(document.Sections.Count);

sealed class TextClient : DocumentExtractionClient
{
    public override async Task<ExtractionDocument> ExtractAsync(Stream document, string identifier, string mediaType, DocumentExtractionOptions? options = null, CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(document, leaveOpen: true);
        var result = new ExtractionDocument(identifier);
        var section = new ExtractionDocumentSection();
        section.Elements.Add(new ExtractionDocumentTextElement(new TextContent(await reader.ReadToEndAsync(cancellationToken))));
        result.Sections.Add(section);
        return result;
    }
}