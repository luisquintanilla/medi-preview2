// S3 probe: replay ImageAlternativeTextEnricher's exact chat call to see why it yields no captions.
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:project ../SpikeKit/SpikeKit.csproj
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property NoWarn=$(NoWarn);MEDI001;EXTEXP0019;MEDE0001;MEAI001;IL2026;IL3050

using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using SpikeKit;

string images = Path.Combine(Path.GetDirectoryName(Here())!, "..", "corpus", "images");
using var vision = Models.Chat(Models.VisionModel);
var system = new ChatMessage(ChatRole.System, "For each of the following images, write a detailed alternative text with fewer than 50 words.");
foreach (int n in new[] { 1, 2 })
{
    var contents = new[] { "route-map.png", "pier-facilities.png" }.Take(n)
        .Select(f => (AIContent)new DataContent(File.ReadAllBytes(Path.Combine(images, f)), "image/png")).ToList();
    try
    {
        var r = await vision.GetResponseAsync<string[]>([system, new(ChatRole.User, contents)], new ChatOptions { Temperature = 0 });
        Console.WriteLine($"[{n} image(s)] raw: {r.Text}");
        Console.WriteLine($"[{n} image(s)] parsed: {(r.TryGetResult(out var res) ? $"{res.Length} item(s): " + string.Join(" || ", res) : "FAILED to parse")}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[{n} image(s)] {ex.GetType().Name}: {ex.Message.Split('\n')[0]}");
    }
}

static string Here([CallerFilePath] string path = "") => path;
