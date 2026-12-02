// The Preview 2 hero, as a blog would show it: a PDF in, an answer out that cites the page it came from.
//   ./run.ps1 s6-hero/hero.cs -Variant v7904   (needs Ollama with nomic-embed-text and qwen2.5:7b)
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.DocumentExtraction@$(Medi)
#:package CommunityToolkit.DocumentExtraction.PdfPig@1.0.0-spike.ctk
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property NoWarn=$(NoWarn);MEDI001;EXTEXP0019;MEDE0001;MEAI001;IL2026;IL3050;CTDE0001

using CommunityToolkit.DocumentExtraction.PdfPig;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DataIngestion;
using Microsoft.Extensions.DataIngestion.Chunkers;
using Microsoft.Extensions.VectorData;
using Microsoft.ML.Tokenizers;
using SpikeKit;
using UglyToad.PdfPig.DocumentLayoutAnalysis.PageSegmenter;

// <hero>
var store = Stores.InMemory(new ContentEmbedder(Models.Embedder()));
var docs = store.GetIngestionRecordCollection<PageRecord>("handbook", 768);

using var pipeline = new IngestionPipeline(
    new DocumentExtractionReader(new PdfPigDocumentExtractionClient(DocstrumBoundingBoxes.Instance)),
    new SectionChunker(new(TiktokenTokenizer.CreateForModel("gpt-4o"))),
    new PageWriter(docs));
await pipeline.ProcessAsync([new FileInfo("../corpus/pdf/handbook.pdf")]).ToListAsync();

string question = "Do assistance dogs need a ticket?";
var sources = await docs.SearchAsync(new TextContent(question), 3).Select(h => $"[p.{h.Record.Page}] {h.Record.Content}").ToListAsync();
var answer = await Models.Chat().GetResponseAsync(
    $"Answer from these sources and cite pages as [p.N].\n{string.Join("\n", sources)}\n\nQ: {question}");
Console.WriteLine(answer.Text);

class PageRecord : IngestionChunkVectorRecord
{
    [VectorStoreData] public int? Page { get; set; }
}

class PageWriter(VectorStoreCollection<Guid, PageRecord> c) : VectorStoreWriter<PageRecord>(c)
{
    protected override PageRecord CreateRecord(IngestionChunk chunk)
    {
        var record = base.CreateRecord(chunk);
        record.Page = chunk.SourceElements.SelectMany(e => e.Sources).Select(s => s.Page.PageNumber).FirstOrDefault(p => p is not null);
        return record;
    }
}
// </hero>
