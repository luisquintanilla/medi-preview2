// S2 consumer: a custom reader that builds the document graph by hand.
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.Markdig@$(Medi)
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);VARIANT_$(Variant.ToUpperInvariant())

using Microsoft.Extensions.AI;
using Microsoft.Extensions.DataIngestion;
#if VARIANT_V7904
using Microsoft.Extensions.Documents;
#endif

Console.WriteLine(typeof(LineReader));

sealed class LineReader : IngestionDocumentReader
{
    public override async Task<IngestionDocument> ReadAsync(Stream source, string identifier, string mediaType, CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(source);
        var document = new IngestionDocument(identifier);
#if VARIANT_V7904
        var section = new ExtractionDocumentSection();
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            section.Elements.Add(new ExtractionDocumentTextElement(new TextContent(line)));
        }
#else
        var section = new IngestionDocumentSection();
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            section.Elements.Add(new IngestionDocumentParagraph(line));
        }
#endif
        document.Sections.Add(section);
        return document;
    }
}
