// S9 truncation check for CommunityToolkit/AI#102 ThrowOnIncompleteReply: one handbook page, MaxOutputTokens=64.
// Run: SPIKE_OLLAMA=1 ./run.ps1 s9-pr-evidence/truncation.cs -Variant v7963
#:package Microsoft.Extensions.DataIngestion.DocumentExtraction@$(Medi)
#:package Microsoft.Extensions.DocumentExtraction.Abstractions@$(Medi)
#:package CommunityToolkit.DocumentExtraction.VisionLanguageModel@1.0.0-spike.ctk102
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property NoWarn=$(NoWarn);MEDI001;EXTEXP0019;MEDE0001;MEAI001;IL2026;IL3050;CTDE0001

using CommunityToolkit.DocumentExtraction.VisionLanguageModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DocumentExtraction;
using System.Runtime.CompilerServices;
using SpikeKit;

string here = Path.GetDirectoryName(Here())!;
string page = Path.Combine(here, "..", "corpus", "pdf", "handbook-p2.png");
using var vision = Models.Chat(Models.VisionModel);
var report = new Report("S9 truncation: #102 ThrowOnIncompleteReply");
var probe = await vision.GetResponseAsync([new ChatMessage(ChatRole.User, [new TextContent("Transcribe this page."), new DataContent(File.ReadAllBytes(page), "image/png")])], new ChatOptions { MaxOutputTokens = 64 });
report.Line($"Raw probe, MaxOutputTokens=64: finish reason {probe.FinishReason?.Value ?? "null"}, {probe.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length} words, {probe.Usage?.OutputTokenCount} output tokens.");
var rows = new List<object?[]>();
foreach (var (label, chat, throwOnIncomplete) in new (string, IChatClient, bool)[] { ("live", vision, true), ("live", vision, false), ("forced Length", new ForceLength(vision), true), ("forced Length", new ForceLength(vision), false) })
{
    var client = new VisionLanguageModelDocumentExtractionClient(chat, new()
    {
        ChatOptions = new() { MaxOutputTokens = 64 },
        ThrowOnIncompleteReply = throwOnIncomplete,
    });
    try
    {
        await using var stream = File.OpenRead(page);
        var doc = await client.ExtractAsync(stream, "handbook-p2.png", "image/png");
        int words = doc.GetText().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        rows.Add([label, throwOnIncomplete, "returned", $"{words} words "]);
    }
    catch (Exception ex)
    {
        rows.Add([label, throwOnIncomplete, ex.GetType().Name, ex.Message.Length > 160 ? ex.Message[..160] : ex.Message]);
    }
}

report.Table(["Finish reason", "ThrowOnIncompleteReply", "Outcome", "Detail"], rows);
string output = Path.Combine(here, "truncation.md");
File.Delete(output);
report.Write(output);

static string Here([CallerFilePath] string path = "") => path;



// Reports the real reply with finish reason Length, as a provider that honors the token limit would.
sealed class ForceLength(IChatClient inner) : DelegatingChatClient(inner)
{
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var response = await base.GetResponseAsync(messages, options, cancellationToken);
        response.FinishReason = ChatFinishReason.Length;
        return response;
    }
}
