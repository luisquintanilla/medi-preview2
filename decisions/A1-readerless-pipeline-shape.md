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

_Pending spike S1. Link its RESULT.md here._

## Decision

_Pending._

## Consequences

_Pending._
