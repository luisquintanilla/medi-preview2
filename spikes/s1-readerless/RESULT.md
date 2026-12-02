# S1 readerless ingestion: result

Status: **done**. Raw output for every variant is in [`results.md`](results.md). The spike is [`s1.cs`](s1.cs).

## Question

Can users ingest content that isn't a file (database rows, API payloads) without a fake reader? Which of the three readerless pipeline shapes gives the best safety for faults, cancellation and telemetry?

## Answer

**Ship the v7904 shape (dotnet/extensions#7904): keep the reader constructor and add a readerless constructor with `Task<IngestionDocument> ProcessAsync(IngestionDocument)`.** Before shipping, fix one bug that exists in all variants: the file loop turns cancellation into per-document failures.

- All readerless shapes remove the fake `FileInfo` workaround. Data, throughput and isolation are the same in all four variants.
- The variants differ in three places:
  - **error telemetry**: dotnet/extensions#7488 has none on the single-document path;
  - **cancellation semantics**: the stream/file loops swallow cancellation;
  - **breaking-change surface**: v7904 also replaces the element model.
- v7904 is the only variant that both traces failures and propagates cancellation. Its document-model replacement is a separate decision (A2/A3) and should be split from the readerless change.

## Setup

- 20 synthetic support-ticket rows (title plus 3 paragraphs each), mapped to `IngestionDocument` by user code.
- `DocumentTokenChunker` with 128 tokens per chunk (o200k).
- `VectorStoreWriter` over the InMemory store.
- Hash embedder from SpikeKit.
- Variants: `port` (Preview 2 on `main`), `v7488`, `v7454`, `v7904`. v0 (Preview 1) has the same shape as `port`, so it's covered by the port column.

## Findings

### 1. API shape and user code

| Variant | How rows get in | User code beyond `ToDocument(row)` |
|---|---|---|
| port | Fake `FileInfo(row.Id)` plus a custom `IngestionDocumentReader` that ignores the file system. | Reader class (~8 lines). The intent is hidden, and `Stream` reads must throw. |
| v7488 | `await pipeline.ProcessAsync(doc)` | Caller-owned loop plus try/catch (~5 lines). |
| v7454 | `await foreach (var r in pipeline.ProcessAsync(IAsyncEnumerable<IngestionDocument>))` | An async iterator over the rows (~4 lines). Returns `IngestionResult` like the file path does. |
| v7904 | `await pipeline.ProcessAsync(doc)` (same as v7488) | Same as v7488. Calling `ProcessAsync(FileInfo)` without a reader throws `InvalidOperationException`. |

All readerless variants produced 20/20 documents, 60 records and clean `DocumentId`s (`ticket-0001`…), with no file-path artifacts.

### 2. Fault isolation (a processor throws on ticket-0004 after 2 of its chunks)

| | port | v7488 | v7454 | v7904 |
|---|---|---|---|---|
| Later docs still ingested | 4/4 | 4/4 | 4/4 | 4/4 |
| Exception escaped to caller | no | no (caller's try/catch) | no | no (caller's try/catch) |
| **Error span (`DataIngestion` source)** | yes | **no** | yes | yes |
| **Error log** | 1 | **0** | 1 | 1 |
| Orphan records, `BatchTokenCount=1` | 1 | 1 | 1 | 1 |
| Orphan records, `BatchTokenCount=10000` | 0 | 0 | 0 | 0 |

- **dotnet/extensions#7488 gap**: `ProcessAsync(IngestionDocument)` has no try/catch, so a failure produces no error activity status and no log. Telemetry for the readerless path is silently weaker than for the file path. v7904 traces, logs and rethrows.
- **Partial writes (all variants)**: `VectorStoreWriter` upserts each batch as it fills. A document that fails after the first batch leaves orphan chunks until it is re-ingested. Re-ingesting cleans up correctly (6 records, the same as a healthy document). Docs must state this. Writer-level atomicity is a post-Preview-2 option (S4).

### 3. Chunk metadata with the default writer

All variants fail 2/2:

> `NotSupportedException: Metadata key 'summary' is not supported. Override SetMetadata in a derived class to handle metadata.`

- `VectorStoreWriter<TRecord>.SetMetadata` (protected virtual) throws by default.
- Every built-in enricher (summary, keywords, sentiment, classification) writes chunk metadata, so **the hero path "add an enricher, write to a vector store" fails out of the box** unless the user subclasses the writer (and usually the record type) to map each key.
- This is a **ship blocker for the hero sample** (tracked for S6). Options:
  - a metadata-bag property on the default record (for example JSON);
  - default to ignoring unknown keys plus logging a warning;
  - make the sample subclass the writer and record. This is the worst option for a first-run experience.

### 4. Cancellation (token cancelled while ticket-0005 is processed, 20 docs)

| | port (file loop) | v7488 | v7454 | v7904 |
|---|---|---|---|---|
| Caller sees `OperationCanceledException` | **no** | yes | **no** | yes |
| Results yielded | 20 (16 carry OCE) | 4 | 20 (16 carry OCE) | 4 |
| Docs written after cancel | 0 | 0 | 0 | 0 |

- The port's file loop and the v7454 stream loop both use `catch (Exception)`. That converts cancellation into one "failed" `IngestionResult` per remaining item, and the enumeration runs to the end.
- No extra work happens, but callers that count failures or alert on them will report 16 spurious failures, and `await foreach` never throws.
- **This bug already exists in the Preview 2 branch** and is not caused by dotnet/extensions#7454. Fix: `catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)` (or rethrow), with a test.
- Only v7904 checks the token explicitly (`ThrowIfCancellationRequested`) in the single-document path.

### 5. Throughput (1000 rows, 5 ms simulated embedding latency)

| DOP | port | v7488 | v7454 | v7904 |
|---|---|---|---|---|
| 1 | 64 docs/s | 64 | 64 | 64 |
| 8 | 503 | 508 | 503 | 507 |

- No variant adds measurable overhead, and all scale linearly with caller-side parallelism.
- One pipeline instance is safe to share across concurrent callers in this test (InMemory store).
- Built-in parallelism is not needed for Preview 2. Document the `Parallel.ForEachAsync` pattern instead.

### 6. Other API notes (for S2)

- Chunker namespaces are inconsistent:
  - `DocumentTokenChunker`, `SectionChunker`, `ElementsChunker` and `SemanticSimilarityChunker` are in `Microsoft.Extensions.DataIngestion.Chunkers`;
  - `HeaderChunker` and `IngestionChunkerOptions` are in the root namespace.
- In v7904, building a document needs `Microsoft.Extensions.Documents.Extraction*` types with **string roles** (`role: "heading"`, `HeadingLevel = 1`) instead of typed `IngestionDocumentHeader` and `IngestionDocumentParagraph`. That's a bigger change to user code than the readerless change itself, and it's less discoverable (no compile-time list of roles).

## Recommendation for A1 (dotnet/extensions#7488 vs #7454 vs #7904)

1. **Shape**: keep the reader constructor (non-breaking for Preview 2 users who adopted the port shape) and add the readerless constructor plus `Task<IngestionDocument> ProcessAsync(IngestionDocument)` with tracing, logging and rethrow. This is v7904's pipeline change.
2. **Batch API**: defer `IAsyncEnumerable<IngestionDocument>` input (v7454) to after Preview 2. A one-line `Parallel.ForEachAsync` covers it, and the stream shape inherits the cancellation bug.
3. **Split v7904**: land the pipeline and readerless part separately from the `Microsoft.Extensions.Documents` element-model replacement, which needs its own decision (A2/A3, S2).
4. **Must-fix before shipping, whichever shape wins**:
   - OCE swallowing in the file loop (and the stream loop if v7454 lands);
   - `SetMetadata` default (finding 3);
   - document orphan chunks on partial failure.

## Limits

- InMemory store only; durable stores are covered by S4.
- Synthetic latency, not a real embedding service.
- Variants were built from local spike branches of the open PRs as of the S7 snapshot. Later pushes to those PRs may change the results; rerun with `.\run.ps1 s1-readerless\s1.cs -Variant <v>`.
