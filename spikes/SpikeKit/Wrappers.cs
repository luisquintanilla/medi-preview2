using System.Net;
using Microsoft.Extensions.AI;

namespace SpikeKit;

/// <summary>
/// Adapts a text embedder to the <see cref="AIContent"/> input that MEDI's vector record exposes.
/// Text is embedded; any other content kind (for example an image chunk) is counted and either rejected or
/// replaced by the fallback text.
/// </summary>
public sealed class ContentEmbedder(IEmbeddingGenerator<string, Embedding<float>> inner, Func<AIContent, string?>? fallback = null)
    : IEmbeddingGenerator<AIContent, Embedding<float>>
{
    public int NonTextInputs { get; private set; }

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<AIContent> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        List<string> texts = [];
        foreach (AIContent c in values)
        {
            if (c is TextContent t) { texts.Add(t.Text); continue; }
            NonTextInputs++;
            texts.Add(fallback?.Invoke(c) ?? throw new NotSupportedException($"Text embedder received {c.GetType().Name}."));
        }
        return inner.GenerateAsync(texts, options, cancellationToken);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : inner.GetService(serviceType, serviceKey);

    public void Dispose() => inner.Dispose();
}

/// <summary>Counts embedding calls and inputs (batch fill).</summary>
public sealed class CountingEmbeddingGenerator<TInput>(IEmbeddingGenerator<TInput, Embedding<float>> inner)
    : DelegatingEmbeddingGenerator<TInput, Embedding<float>>(inner)
{
    private int _calls, _inputs;
    public int Calls => _calls;
    public int Inputs => _inputs;
    public double AverageBatch => _calls == 0 ? 0 : (double)_inputs / _calls;

    public override Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<TInput> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        var list = values as IList<TInput> ?? values.ToList();
        Interlocked.Increment(ref _calls);
        Interlocked.Add(ref _inputs, list.Count);
        return base.GenerateAsync(list, options, cancellationToken);
    }
}

/// <summary>Deterministic, offline embedder (hashing trick) for throughput and fault spikes that must not depend on a model.</summary>
public sealed class HashEmbedder(int dimensions = 256, int delayMs = 0) : IEmbeddingGenerator<string, Embedding<float>>
{
    public int Dimensions => dimensions;

    public async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        if (delayMs > 0) await Task.Delay(delayMs, cancellationToken);
        GeneratedEmbeddings<Embedding<float>> result = [];
        foreach (string v in values)
        {
            float[] vec = new float[dimensions];
            foreach (string w in v.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                vec[(int)((uint)StableHash(w.ToLowerInvariant()) % (uint)dimensions)] += 1;
            float norm = MathF.Sqrt(vec.Sum(x => x * x));
            if (norm > 0) for (int i = 0; i < vec.Length; i++) vec[i] /= norm;
            result.Add(new Embedding<float>(vec));
        }
        return result;
    }

    private static int StableHash(string s) { unchecked { int h = 23; foreach (char c in s) h = h * 31 + c; return h; } }

    public object? GetService(Type serviceType, object? serviceKey = null) => serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;
    public void Dispose() { }
}

/// <summary>Chat client that fails (HTTP 429) on the listed call numbers (1-based); otherwise delegates or answers "ok".</summary>
public sealed class FaultyChatClient(IChatClient? inner, params int[] failOnCalls) : IChatClient
{
    private int _calls;
    public int Calls => _calls;

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        int n = Interlocked.Increment(ref _calls);
        if (failOnCalls.Contains(n))
            throw new HttpRequestException($"Simulated 429 on call {n}", null, HttpStatusCode.TooManyRequests);
        return inner?.GetResponseAsync(messages, options, cancellationToken)
            ?? Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => serviceKey is null && serviceType.IsInstanceOfType(this) ? this : inner?.GetService(serviceType, serviceKey);
    public void Dispose() => inner?.Dispose();
}
