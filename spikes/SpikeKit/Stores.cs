using Azure.Search.Documents.Indexes;
using CommunityToolkit.VectorData.AzureAISearch;
using CommunityToolkit.VectorData.InMemory;
using CommunityToolkit.VectorData.PgVector;
using Npgsql;
using Pgvector.Npgsql;
using CommunityToolkit.VectorData.Qdrant;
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

    /// <summary>Local Qdrant on localhost:6334 (gRPC); set SPIKE_QDRANT=1 when one is running.</summary>
    public static VectorStore Qdrant(IEmbeddingGenerator? generator) =>
        new QdrantVectorStore(new global::Qdrant.Client.QdrantClient("localhost"), ownsClient: true, new() { EmbeddingGenerator = generator });

    /// <summary>Azure AI Search with Entra ID (AZURE_SEARCH_ENDPOINT); local auth is disabled on the service.</summary>
    public static VectorStore AzureAISearch(IEmbeddingGenerator? generator) =>
        new AzureAISearchVectorStore(
            new SearchIndexClient(new Uri(Required("AZURE_SEARCH_ENDPOINT")), Models.Credential),
            new() { EmbeddingGenerator = generator });

    /// <summary>Azure Database for PostgreSQL (pgvector) with Entra ID: the access token is the password.
    /// AZURE_PG_HOST, AZURE_PG_USER (Entra principal name), AZURE_PG_DATABASE (default "postgres").</summary>
    public static VectorStore PgVector(IEmbeddingGenerator? generator)
    {
        var csb = new NpgsqlConnectionStringBuilder
        {
            Host = Required("AZURE_PG_HOST"),
            Username = Required("AZURE_PG_USER"),
            Database = Models.Env("AZURE_PG_DATABASE") ?? "postgres",
            SslMode = SslMode.Require,
        };
        var builder = new NpgsqlDataSourceBuilder(csb.ConnectionString);
        builder.UsePeriodicPasswordProvider(
            async (_, ct) => (await Models.Credential.GetTokenAsync(
                new Azure.Core.TokenRequestContext(["https://ossrdbms-aad.database.windows.net/.default"]), ct)).Token,
            TimeSpan.FromMinutes(30), TimeSpan.FromSeconds(5));
        builder.UseVector();
        return new PostgresVectorStore(builder.Build(), ownsDataSource: true, new() { EmbeddingGenerator = generator });
    }

    /// <summary>Local pgvector container on 127.0.0.1:5432 with trust auth (no password):
    /// <c>docker run -d -e POSTGRES_HOST_AUTH_METHOD=trust -p 127.0.0.1:5432:5432 pgvector/pgvector:pg17</c>.</summary>
    public static VectorStore PgVectorLocal(IEmbeddingGenerator? generator)
    {
        var builder = new NpgsqlDataSourceBuilder("Host=127.0.0.1;Port=5432;Username=postgres;Database=postgres");
        builder.UseVector();
        return new PostgresVectorStore(builder.Build(), ownsDataSource: true, new() { EmbeddingGenerator = generator });
    }

    private static string Required(string name) =>
        Models.Env(name) ?? throw new InvalidOperationException($"Set {name} (see spikes/local/azure.env).");

    public static VectorStore Create(string kind, IEmbeddingGenerator? generator) => kind switch
    {
        "inmemory" => InMemory(generator),
        "sqlite" => Sqlite(generator),
        "qdrant" => Qdrant(generator),
        "azure-ai-search" => AzureAISearch(generator),
        "pgvector" => PgVector(generator),
        "pgvector-local" => PgVectorLocal(generator),
        _ => throw new NotSupportedException($"Store '{kind}' is not available in this environment."),
    };
}
