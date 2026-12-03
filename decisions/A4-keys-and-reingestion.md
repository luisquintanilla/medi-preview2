# A4: Keys and re-ingestion

- **Status:** Proposed
- **Evidence:** spike S4 (see `spikes/` and [plan.md](../plan.md), Phase A)
- **Deciders:** owner, with dotnet/extensions maintainers for public API

## Question

What identifies a document and a chunk so that re-ingesting a changed source replaces stale chunks correctly?

## Options under test

- Key on the source path or URI.
- Key on a content hash.
- Combine a source key with a content hash, and delete stale chunks by source key.

## Evidence

Spike S4, [RESULT.md](../spikes/s4-stores/RESULT.md). Identical numbers on InMemory, SQLite-vec, a local Qdrant server and Azure Database for PostgreSQL (pgvector), so the findings come from writer and reader logic, not the store. Azure AI Search fails with the default record (last two rows) and matches the others with a workaround record.

| Scenario | Result on every store |
|---|---|
| Re-ingest unchanged or edited docs | replaced cleanly |
| Doc now yields **zero chunks** | reports **success**, keeps 5 stale chunks |
| **Empty** Markdown file | `ArgumentException`, keeps 5 stale chunks |
| Source file deleted | 5 stale chunks; no delete API |
| Same files from a second folder | 11 → **22** records (absolute-path `DocumentId`) |
| Guid auto keys (dotnet/extensions#7423) | work |
| Document over 1,000 chunks, pgvector, large table (parallel scan) | re-ingest leaves **1,000 to 1,374 orphans**: old keys are paged with `Skip` and no `ORDER BY`; `OrderBy(Key)` misses 0 |
| Azure AI Search, default record | **every ingest fails**: `DocumentId` is not filterable (Preview 1 had `IsIndexed = true`; dropped in dotnet/extensions#7396) |
| Azure AI Search, `DocumentId` indexed | upsert fails: unmapped `Content` and `Embedding` are serialized; `[JsonIgnore]` on both fixes it |

S6 and S8 hit the same zero-chunk class: a heading-only document and fenced code, HTML and math blocks yield 0 chunks with `Succeeded=true`.

## Decision

**Recommended, awaiting owner sign-off:**
1. **Preview 2 blockers:**
   - a document that yields zero chunks purges its old chunks (and the zero-chunk case is visible to the caller);
   - an empty Markdown file yields an empty document, not an exception;
   - the default `DocumentId` is stable: relative to the ingested directory, or set by an identifier option;
   - the writer's pre-existing key lookup is ordered by key, with a test over 1,000 chunks (same code on `main`);
   - `IngestionChunkVectorRecord` works on Azure AI Search: `IsIndexed = true` on `DocumentId`, `[JsonIgnore]` on `Content` and `Embedding`. This is a regression from Preview 1 and a small, separate PR.
2. **Should-fix:** `VectorStoreWriter.DeleteAsync(documentId)`.
3. **Keys:** keep Guid auto keys; land dotnet/extensions#7789 for Azure AI Search.
4. **After Preview 2:** content-hash skip to avoid re-embedding unchanged documents.

## Consequences

- The "production-ready store" pillar is worded as "predictable re-ingest and deletes", not "production-ready", until the blockers land.
- Docs (E3) cover replace-by-`DocumentId`, regenerated keys ("cite by `DocumentId`, not `Key`") and deletes.
- pgvector works with the default record. Cosmos DB, Pinecone and other stores that require declared filterable fields are untested; the record fix should cover them.
- Add a test that every store-facing property the writer filters on is indexed, so this regression can't return silently.
