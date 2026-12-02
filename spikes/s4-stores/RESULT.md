# S4 keys and re-ingestion: result

Status: **done for InMemory, SQLite-vec and Qdrant** (local Qdrant 1.20.3 server, `CommunityToolkit.VectorData.Qdrant` 1.0.1). pgvector and Azure AI Search are **not tested**: this environment has no Postgres and no cloud credentials. Raw output is in [`results.md`](results.md); the spike is [`s4.cs`](s4.cs).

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

The results are identical on `port` and dotnet/extensions#7904. v7904 adds a `CreateRecord` virtual to the writer but doesn't change lifecycle behavior. The readerless PRs (dotnet/extensions#7488, dotnet/extensions#7454) don't touch the writer.

## Evidence

The corpus has 6 Markdown docs split into 16 chunks (`HeaderChunker`, 200 tokens), written with `VectorStoreWriter` default options (`IncrementalIngestion = true`). All three stores gave the same numbers.

| Scenario | InMemory | SQLite-vec | Qdrant |
|---|---|---|---|
| Ingest twice, unchanged: records after 1st / after 2nd | 16 / 16 | 16 / 16 | 16 / 16 |
| Edit a doc (drop an appendix), re-ingest: chunks with the removed text | 1 → 0 | 1 → 0 | 1 → 0 |
| Empty file, re-ingest: records for that doc (expected 0) | 5 → **5** (reader throws) | 5 → **5** | 5 → **5** |
| Content-free doc (`<!-- comment -->` only), re-ingest: result / records (expected 0) | **succeeded** / **5** | **succeeded** / **5** | **succeeded** / **5** |
| Delete a source file, re-ingest the folder: stale records | **5** | **5** | **5** |
| Same files from a second folder: records before → after | 11 → **22** | 11 → **22** | 11 → **22** |
| Same, with a relative-id reader wrapper | 11 → 11 | 11 → 11 | 11 → 11 |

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

### Code-review risk (not exercised)

`GetPreExistingChunksIdsAsync` pages with `Skip` and no ordering (1,000 per page in Release builds). On stores without a stable default order, a document with more than 1,000 chunks could miss keys and leave orphans. This needs a test on SQLite or pgvector with more than 1,000 chunks, or an explicit `OrderBy` on the key.

### Keys per store

| Store | Guid auto keys (dotnet/extensions#7423) | Evidence |
|---|---|---|
| InMemory | works | this spike |
| SQLite-vec | works | this spike |
| Azure AI Search | write works per dotnet/extensions#7789, but the template's DI registration only offers `string` keys; dotnet/extensions#7789 (open, targets `main`) switches the template's read side to `string` | PR description; not run here |
| Qdrant | works | this spike (local server, gRPC) |
| pgvector | untested | needs a container |

## Recommendation for A4

1. **Preview 2 blockers**:
   - fix findings 1 and 2, with tests;
   - make default file ids stable (relative to the ingested directory) or add an identifier option, then update samples (finding 3).
2. **Preview 2 should-fix**: add `DeleteAsync(documentId)` on `VectorStoreWriter` (finding 4). Without it, the "keep your index in sync" story in docs is a code snippet against the raw collection.
3. **Template keys**: keep Guid auto keys and land dotnet/extensions#7789 for Azure AI Search. Qdrant is verified. pgvector and Azure AI Search remain unverified; run them when Postgres or credentials are available.
4. **Docs (E3)** must cover:
   - re-ingest semantics (replace by `DocumentId`);
   - orphan chunks on partial failure (S1);
   - keys being regenerated on every run;
   - deletes being the caller's job until the API exists.
5. **Post-Preview-2**: content-hash skip to avoid re-embedding unchanged documents.

## Limits

- Two embedded stores and one server store (Qdrant). Findings 1 to 4 reproduce identically on all three, which confirms they come from writer and reader logic. pgvector and Azure AI Search key behavior is unverified.
- To include Qdrant, start a local server on port 6334 and set `SPIKE_QDRANT=1`.
- Hash embeddings; no retrieval-quality claims.
- Rerun with `.\run.ps1 s4-stores\s4.cs -Variant port` (or `v7904`).
