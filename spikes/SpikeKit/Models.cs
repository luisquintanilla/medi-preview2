using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;

namespace SpikeKit;

/// <summary>
/// Model factories. Default: local Ollama through its OpenAI-compatible endpoint (free, reproducible).
/// Cloud confirmation runs set SPIKE_ENDPOINT / SPIKE_API_KEY (environment or user-secrets, never in files)
/// to any OpenAI-compatible endpoint, for example an Azure OpenAI v1 endpoint.
/// </summary>
public static class Models
{
    public static string Endpoint => Env("SPIKE_ENDPOINT") ?? "http://localhost:11434/v1";
    public static string EmbeddingModel => Env("SPIKE_EMBED_MODEL") ?? "nomic-embed-text";
    public static string ChatModel => Env("SPIKE_CHAT_MODEL") ?? "qwen2.5:7b";
    public static string VisionModel => Env("SPIKE_VISION_MODEL") ?? "qwen2.5vl:3b";
    public static bool IsLocal => Env("SPIKE_ENDPOINT") is null;
    public static string Describe => IsLocal ? $"local ({EmbeddingModel}, {ChatModel})" : $"cloud ({EmbeddingModel}, {ChatModel})";

    public static int EmbeddingDimensions => int.TryParse(Env("SPIKE_EMBED_DIMS"), out int d) ? d : 768;

    private static OpenAIClient Client() => new(
        new ApiKeyCredential(Env("SPIKE_API_KEY") ?? "ollama"),
        new OpenAIClientOptions { Endpoint = new Uri(Endpoint), NetworkTimeout = TimeSpan.FromMinutes(5) });

    public static IEmbeddingGenerator<string, Embedding<float>> Embedder() =>
        Client().GetEmbeddingClient(EmbeddingModel).AsIEmbeddingGenerator();

    public static IChatClient Chat(string? model = null) =>
        Client().GetChatClient(model ?? ChatModel).AsIChatClient();

    private static string? Env(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } v ? v : null;
}
