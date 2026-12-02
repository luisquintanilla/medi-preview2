// S2 consumer: the Preview-1-style hero path. No document-model types are named.
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.Markdig@$(Medi)
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);VARIANT_$(Variant.ToUpperInvariant())

using Microsoft.Extensions.DataIngestion;
using Microsoft.ML.Tokenizers;
using SpikeKit;

var store = Stores.InMemory(new ContentEmbedder(new HashEmbedder(256)));
var collection = store.GetIngestionRecordCollection("docs", 256);
using var writer = new VectorStoreWriter<IngestionChunkVectorRecord>(collection);
var chunker = new HeaderChunker(new IngestionChunkerOptions(TiktokenTokenizer.CreateForModel("gpt-4o")));
using var pipeline = new IngestionPipeline(new MarkdownReader(), chunker, writer);
await foreach (var result in pipeline.ProcessAsync(new DirectoryInfo("docs")))
{
    Console.WriteLine($"{result.DocumentId}: {result.Succeeded}");
}
