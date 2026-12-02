// S2 consumer: reads the document graph only through var/foreach, never naming an element type.
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:package Microsoft.Extensions.DataIngestion.Markdig@$(Medi)
#:package Microsoft.ML.Tokenizers.Data.O200kBase@1.0.1
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);VARIANT_$(Variant.ToUpperInvariant())

using Microsoft.Extensions.DataIngestion;

var document = await new MarkdownReader().ReadAsync(new FileInfo("doc.md"));
foreach (var section in document.Sections)
{
    Console.WriteLine(section.Elements.Count);
}
