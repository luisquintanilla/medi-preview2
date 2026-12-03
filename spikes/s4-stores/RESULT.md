# S4 keys and re-ingestion: result

Status: **done for InMemory, SQLite-vec, Qdrant, pgvector and Azure AI Search.** Qdrant is a local 1.20.3 server (`CommunityToolkit.VectorData.Qdrant` 1.0.1). pgvector (`CommunityToolkit.VectorData.PgVector` 1.0.2) and Azure AI Search (`CommunityToolkit.VectorData.AzureAISearch` 1.0.1) are throwaway Azure resources with Entra-only auth (no keys or passwords). The cloud runs are v7904 only. Qdrant and pgvector were later rerun locally in Docker (`qdrant/qdrant:v1.20.3`, `pgvector/pgvector:pg17`), which added the Qdrant vector-search row and the >1,000-chunk paging spike ([`paging.cs`](paging.cs), finding 8). Raw output is in [`results.md`](results.md); the spike is [`s4.cs`](s4.cs).

## Question

Can we claim "production-ready store" for Preview 2? Specifically:
- Does re-ingesting a document replace its chunks cleanly?
- Is there a delete path?
- Do Guid auto keys (dotnet/extensions#7423) work?

## Answer

**Not yet.** The happy path works: re-ingesting the same or an edited file replaces its chunks, and Guid auto keys work on both stores tested. The lifecycle edges fail, though, and three of them silently leave stale or duplicate data:

| # | Finding | Severity |
|---|---|---|
| 1 | A document that now yields **zero chunks** reports **success** but keeps all of its old chunks. | **Blocker** (silent wrong answers) |
| 2 | An **empty file** fails in `MarkdownReader` (`ArgumentException: Argument is an empty string`), so its old chunks also stay. | Blocker (same fix area) |
| 3 | The default `DocumentId` is the **absolute file path**. Ingesting the same files from another folder, machine or container **duplicates every chunk**, and machine paths (including user names) are persisted in the store. | **Blocker** for the "production-ready" claim; privacy concern |
| 4 | There is **no delete-by-document API**. A deleted source leaves its chunks until user code queries by `DocumentId` and deletes the keys (5 lines, shown below). | Should-fix (API gap) |
| 5 | Every re-ingest re-embeds every chunk (16 of 16) and issues new keys (0 of 16 kept). | Post-Preview-2 (cost); docs must say "cite by `DocumentId`, not `Key`" |
| 6 | **Azure AI Search rejects every ingest with the default record**: `'DocumentId' is not a filterable field`. `IngestionChunkVectorRecord.DocumentId` is not `IsIndexed`, but the writer filters on it to replace a document's chunks. | **Blocker** (regression from Preview 1) |
| 7 | With `DocumentId` indexed, Azure AI Search then rejects the upsert: `Cannot find nested property 'Content'`. The record's unmapped `Content` and `Embedding` properties are serialized and sent. | **Blocker** (same fix PR) |
| 8 | On pgvector, re-ingesting a document with **more than 1,000 chunks** leaves **1,000 to 1,374 orphan chunks per revision**, once the table is big enough for Postgres to pick a parallel scan. The writer pages old keys with `Skip` and no `ORDER BY`. Adding `OrderBy(Key)` to the same paging misses 0 keys. | **Blocker** (silent wrong answers; one-line fix) |

The results are identical on `port` and dotnet/extensions#7904. v7904 adds a `CreateRecord` virtual to the writer but doesn't change lifecycle behavior. The readerless PRs (dotnet/extensions#7488, dotnet/extensions#7454) don't touch the writer.

## Evidence

The corpus has 6 Markdown docs split into 16 chunks (`HeaderChunker`, 200 tokens), written with `VectorStoreWriter` default options (`IncrementalIngestion = true`). Every store that accepts the default record gave the same numbers. Azure AI Search accepts only the workaround record (findings 6 and 7), and with it the numbers match too.

| Scenario | InMemory | SQLite-vec | Qdrant | pgvector | Azure AI Search, default record | Azure AI Search, workaround record |
|---|---|---|---|---|---|---|
| Ingest twice, unchanged: records after 1st / after 2nd | 16 / 16 | 16 / 16 | 16 / 16 | 16 / 16 | **0 / 0 (all 12 ingests fail)** | 16 / 16 |
| Vector search with a stored chunk's text returns that chunk, and content round-trips | yes | yes | yes | yes | - | yes |
| Edit a doc (drop an appendix), re-ingest: chunks with the removed text | 1 → 0 | 1 → 0 | 1 → 0 | 1 → 0 | - | 1 → 0 |
| Empty file, re-ingest: records for that doc (expected 0) | 5 → **5** (reader throws) | 5 → **5** | 5 → **5** | 5 → **5** | - | 5 → **5** |
| Content-free doc (`<!-- comment -->` only), re-ingest: result / records (expected 0) | **succeeded** / **5** | **succeeded** / **5** | **succeeded** / **5** | **succeeded** / **5** | - | **succeeded** / **5** |
| Delete a source file, re-ingest the folder: stale records | **5** | **5** | **5** | **5** | - | **5** |
| Same files from a second folder: records before → after | 11 → **22** | 11 → **22** | 11 → **22** | 11 → **22** | - | 11 → **22** |
| Same, with a relative-id reader wrapper | 11 → 11 | 11 → 11 | 11 → 11 | 11 → 11 | - | 11 → 11 |

The vector-search row was added after the first Qdrant run. The local Docker rerun on v7904 filled it in, and a local pgvector (`pgvector-local`) matched the Azure pgvector on every row (see the `v7904` section at the end of [`results.md`](results.md)).

### Root causes (from source)

- **Finding 1.**
  - `VectorStoreWriter.WriteAsync` looks up pre-existing keys inside the `await foreach` over chunks. It deletes them only if at least one chunk arrived, so zero chunks means no delete.
  - The writer also learns the document only from `chunk.Document`, so it can't purge without a chunk.
  - Fix: pass the document (or its id) to `WriteAsync`, or have the pipeline call a delete method when a document yields no chunks. Add a test.
- **Finding 2.** `MarkdownReader` rejects empty content. It should return an empty document, which then reaches the fix for finding 1.
- **Finding 3.**
  - `IngestionDocumentReader.ReadAsync(FileInfo)` uses `FileInfo.FullName` ("entire path is more unique"), and `MarkdownReader` is sealed.
  - The workaround is a wrapper reader that overrides `ReadAsync(FileInfo, identifier, …)` (about 6 lines, in `s4.cs`).
  - Fix options:
    - `ProcessAsync(DirectoryInfo)` uses paths relative to the directory;
    - add an identifier selector on `IngestionPipelineOptions`;
    - at minimum, docs and samples must use stable ids.
- **Finding 4.** Workaround used in the spike:

  ```csharp
  var keys = new List<Guid>();
  await foreach (var r in collection.GetAsync(r => r.DocumentId == id, top: 1000)) keys.Add(r.Key);
  await collection.DeleteAsync(keys);
  ```

  It belongs on the writer, for example `VectorStoreWriter.DeleteAsync(string documentId)`, reusing its existing paginated key lookup.
- **Finding 6.**
  - Preview 1 declared `DocumentId` with `IsIndexed = true` in the writer's collection definition. dotnet/extensions#7396 ("Enhancing VectorStoreWriter for better RAG support") moved the schema onto `IngestionChunkVectorRecord` attributes and dropped the flag. `main` still has the Preview 1 definition, so only the Preview 2 branch and dotnet/extensions#7904 are affected.
  - Stores that can filter on any field (InMemory, SQLite, Qdrant, pgvector) don't notice. Stores that require filterable fields to be declared do. Azure AI Search is confirmed; Cosmos DB and Pinecone are likely affected but untested.
  - No open PR fixes it (searched for `IngestionChunkVectorRecord` and "DocumentId IsIndexed").
  - Fix: `[VectorStoreData(IsIndexed = true)]` on `DocumentId`, plus a test asserting the record definition marks it indexed.
- **Finding 7.**
  - The Azure AI Search connector serializes the whole record with System.Text.Json. `Content` and `Embedding` are public properties that aren't mapped as data or vector properties, so they are sent, and the service rejects the unknown field.
  - Fix in MEDI: `[JsonIgnore]` on both. The alternative, a connector change to serialize only mapped properties, would also help custom record types.
  - Workaround used in the spike (from `s4.cs`):

    ```csharp
    sealed class IndexedRecord : IngestionChunkVectorRecord
    {
        [VectorStoreData(IsIndexed = true)]
        public override string DocumentId { get; set; } = string.Empty;

        [JsonIgnore]
        public override AIContent? Content { get => base.Content; set => base.Content = value; }

        [JsonIgnore]
        public override AIContent? Embedding => base.Embedding;
    }
    ```

### Finding 8: paging without an order (measured)

`VectorStoreWriter.GetPreExistingChunksIdsAsync` collects a document's old keys with `GetAsync(r => r.DocumentId == id, top: 1000, new() { Skip = keys.Count })` and no `OrderBy`. The code is the same on `main`, so this isn't a Preview 2 regression. The pgvector connector turns it into `SELECT … WHERE "DocumentId" = $1 OFFSET 1000 LIMIT 1000`, with no `ORDER BY` (captured with `log_statement = all`). `DocumentId` has no index, so Postgres scans the table, and SQL guarantees no row order without `ORDER BY`.

[`paging.cs`](paging.cs) ingests one document of 2,400 chunks, then re-ingests it 4 times with every chunk changed. Three neighbor documents are re-ingested between revisions.

| Run | Table size | Plan | Orphans per revision (big doc) | Writer-style paging misses | `OrderBy(Key)` misses | Output |
|---|---|---|---|---|---|---|
| InMemory, SQLite-vec, Qdrant, pgvector; neighbors of 40 chunks | small | serial | 0 | 0 | not measured | [`paging.md`](paging.md) |
| pgvector, parallel plans forced; neighbors of 40 chunks | small (a few hundred pages) | parallel, but one process reads it all | 0 | 0 | not measured | [`paging-pg-parallel.md`](paging-pg-parallel.md) |
| pgvector, **default settings**; neighbors of 10,000 chunks | ~146 MB | `Gather`, 4 workers, `Parallel Seq Scan` (Postgres chose it unprompted) | **1,000 to 1,374** (revisions 1 to 4) | **1,000 to 1,563** | **0** | [`paging-pg-large.md`](paging-pg-large.md) |

- Parallel workers return rows in a different order on every call, so `OFFSET` pages overlap and skip. Even on revision 0, paging returns 2,400 rows but only 1,400 distinct keys.
- The writer then deletes only the keys it saw, and the rest stay as orphans that keep answering searches with old text. The orphan count drifts by revision because some orphans get deleted on a later pass.
- The neighbor documents (10,000 chunks each) also exceed 1,000 chunks, so they get orphans too ("Neighbor docs intact" = no).
- A table only reaches this size in a real index (tens of thousands of chunks across all documents). Small tests and demos won't show it, which makes it a silent production bug.
- The in-memory store, SQLite-vec and Qdrant were stable at the small size. They weren't rerun at the large size. Qdrant scrolls in id order, and SQLite in rowid order, but neither is guaranteed by the abstraction.

Fix (one line, all stores): `new() { Skip = keys.Count, OrderBy = o => o.Ascending(r => r.Key) }` (or the record's key property in the writer's generic form), plus a test with more than 1,000 chunks against a store that doesn't keep insertion order.

### Keys per store

| Store | Guid auto keys (dotnet/extensions#7423) | Evidence |
|---|---|---|
| InMemory | works | this spike |
| SQLite-vec | works | this spike |
| Azure AI Search | works, but only with the workaround record (findings 6 and 7). The template's DI registration only offers `string` keys; dotnet/extensions#7789 (open, targets `main`) switches the template's read side to `string` | this spike |
| Qdrant | works | this spike (local server, gRPC) |
| pgvector | works with the default record | this spike (Azure Database for PostgreSQL, `vector` extension, Entra token auth; and local `pgvector/pgvector:pg17` in Docker) |

## Recommendation for A4

1. **Preview 2 blockers**:
   - fix findings 1 and 2, with tests;
   - make default file ids stable (relative to the ingested directory) or add an identifier option, then update samples (finding 3);
   - fix findings 6 and 7 in one small PR (`IsIndexed` on `DocumentId`, `[JsonIgnore]` on `Content` and `Embedding`), with a test. Until then, the Azure AI Search template path in Preview 2 is broken;
   - fix finding 8 by ordering the key lookup by key, with a test on more than 1,000 chunks. Without it, large documents leave orphans on pgvector.
2. **Preview 2 should-fix**: add `DeleteAsync(documentId)` on `VectorStoreWriter` (finding 4). Without it, the "keep your index in sync" story in docs is a code snippet against the raw collection.
3. **Template keys**: keep Guid auto keys and land dotnet/extensions#7789 for Azure AI Search. Qdrant and pgvector are verified. Azure AI Search keys are verified with the workaround record.
4. **Docs (E3)** must cover:
   - re-ingest semantics (replace by `DocumentId`);
   - orphan chunks on partial failure (S1);
   - keys being regenerated on every run;
   - deletes being the caller's job until the API exists.
5. **Post-Preview-2**: content-hash skip to avoid re-embedding unchanged documents.

## Limits

- Two embedded stores and three server stores. Findings 1 to 4 reproduce identically on all five, which confirms they come from writer and reader logic. Cosmos DB, Pinecone and other filter-strict stores are untested.
- `SPIKE_STORES` picks the stores (for example `inmemory,sqlite,qdrant,pgvector,azure-ai-search`). Qdrant needs a local server on port 6334 (`docker run -d -p 127.0.0.1:6333:6333 -p 127.0.0.1:6334:6334 qdrant/qdrant:v1.20.3`). `pgvector-local` needs a throwaway local Postgres (`docker run -d -p 127.0.0.1:5432:5432 -e POSTGRES_HOST_AUTH_METHOD=trust pgvector/pgvector:pg17`, then `create extension vector`). Trust auth is for a disposable container bound to localhost only. The paging spike takes `SPIKE_NEIGHBOR_SECTIONS` (for example `10000`) and `SPIKE_OUT`. The cloud stores read endpoints from the git-ignored `local/azure.env` and authenticate with the Azure CLI login, so no secrets are in the repo.
- Hash embeddings; no retrieval-quality claims.
- Rerun with `.\run.ps1 s4-stores\s4.cs -Variant port` (or `v7904`).
