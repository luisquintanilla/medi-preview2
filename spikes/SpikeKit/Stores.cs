using CommunityToolkit.VectorData.InMemory;
using CommunityToolkit.VectorData.SqliteVec;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;

namespace SpikeKit;

public static class Stores
{
    public static VectorStore InMemory(IEmbeddingGenerator? generator) =>
        new InMemoryVectorStore(new() { EmbeddingGenerator = generator });

    /// <summary>SQLite-vec store in a fresh temp file (never committed).</summary>
    public static VectorStore Sqlite(IEmbeddingGenerator? generator, string? path = null)
    {
        path ??= Path.Combine(Path.GetTempPath(), $"spike-{Guid.NewGuid():N}.db");
        return new SqliteVectorStore($"Data Source={path};Pooling=false", new() { EmbeddingGenerator = generator });
    }

    public static VectorStore Create(string kind, IEmbeddingGenerator? generator) => kind switch
    {
        "inmemory" => InMemory(generator),
        "sqlite" => Sqlite(generator),
        _ => throw new NotSupportedException($"Store '{kind}' is not available in this environment."),
    };
}
