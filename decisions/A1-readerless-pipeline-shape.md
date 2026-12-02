# A1: Readerless pipeline shape

- **Status:** Proposed
- **Evidence:** spike S1 (see `spikes/` and [plan.md](../plan.md), Phase A)
- **Deciders:** owner, with dotnet/extensions maintainers for public API

## Question

How should a pipeline accept documents that were already extracted, so that no reader is needed?

## Options under test

- Single document: `Task<IngestionDocument> ProcessAsync(IngestionDocument)`, with the reader moved into the file overloads (#7488).
- Streaming: `IAsyncEnumerable<IngestionResult> ProcessAsync(IAsyncEnumerable<IngestionDocument>)` (#7453, #7454, #7904).
- Both, with the single-document overload implemented on top of streaming.

## Evidence

Spike S1, [RESULT.md](../spikes/s1-readerless/RESULT.md). 20 database rows, 4 variants (port, dotnet/extensions#7488, dotnet/extensions#7454, dotnet/extensions#7904).

| | port | #7488 | #7454 | #7904 |
|---|---|---|---|---|
| Ingest rows without a fake `FileInfo` | no | yes | yes | yes |
| Error span and log on failure | yes | **no** | yes | yes |
| Caller sees cancellation | **no** | yes | **no** | yes |
| Reader constructor kept | yes | no | no | yes |
| Element model change bundled | no | no | no | **yes** |

S6 reused the v7904 shape for the hero ([RESULT.md](../spikes/s6-hero/RESULT.md)) with no friction.

## Decision

**Recommended, awaiting owner sign-off:**
- Adopt the dotnet/extensions#7904 pipeline shape: keep the reader constructor and add a readerless constructor with `Task<IngestionDocument> ProcessAsync(IngestionDocument)`.
- Land it **separately from** #7904's document-model replacement, which A2 and A3 decide.
- Defer `IAsyncEnumerable<IngestionDocument>` input to a later preview.

## Consequences

- Phase C must fix two bugs whatever shape lands: the file loop turns `OperationCanceledException` into per-document failures, and the `SetMetadata` default.
- dotnet/extensions#7488 and dotnet/extensions#7454 get close comments that point at the chosen shape (drafted for owner approval; not posted).
- Docs show the caller-owned loop plus try/catch for many documents.
