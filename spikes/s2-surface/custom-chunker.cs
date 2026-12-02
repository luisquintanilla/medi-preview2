// S2 consumer: a custom chunker that pattern-matches element types (one chunk per paragraph).
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.Markdig@$(Medi)
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);VARIANT_$(Variant.ToUpperInvariant())

using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DataIngestion;
#if VARIANT_V7904
using Microsoft.Extensions.Documents;
#endif

Console.WriteLine(typeof(ParagraphChunker));

sealed class ParagraphChunker : IngestionChunker
{
    public override async IAsyncEnumerable<IngestionChunk> ProcessAsync(IngestionDocument document, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.Yield();
        foreach (var element in document.EnumerateContent())
        {
#if VARIANT_V7904
            if (element is ExtractionDocumentTextElement { Role: null } text)
            {
                yield return new IngestionChunk(text.Content!, document, 1);
            }
#else
            if (element is IngestionDocumentParagraph paragraph)
            {
                yield return new IngestionChunk(new TextContent(paragraph.Text), document, 1);
            }
#endif
        }
    }
}
