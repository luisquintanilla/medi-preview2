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

_Pending spike S4. Link its RESULT.md here._

## Decision

_Pending._

## Consequences

_Pending._
