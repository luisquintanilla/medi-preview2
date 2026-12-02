# A3: Image caption vs OCR projection

- **Status:** Proposed
- **Evidence:** spike S3 (see `spikes/` and [plan.md](../plan.md), Phase A)
- **Deciders:** owner, with dotnet/extensions maintainers for public API

## Question

When an extracted image has OCR text, a caption, or both, what does the ingestion document project into chunks?

## Options under test

- Caption only.
- OCR text only.
- Both, with a deterministic rule and provenance kept on each.

## Evidence

Spike S3, [RESULT.md](../spikes/s3-images/RESULT.md). Recall@5 by question bucket:

| Projection | Body (12) | Figure-OCR (5) | Caption (3) |
|---|---|---|---|
| P0 `AlternativeText ?? Text` (current) | 91.7% | **60%** | 100% |
| **P1 caption + OCR** | 91.7% | **100%** | 100% |
| P3 dedicated image chunk | 91.7% | 100% | 100% |

- The current rule discards verbatim OCR for a model caption. On the facilities table, the caption dropped facts and hallucinated one.
- **It happens out of the box with cloud providers, with no enricher** (S9, [RESULT.md](../spikes/s9-pr-evidence/RESULT.md)). Document Intelligence and Content Understanding (`prebuilt-layout`) set both a short caption and the figure's OCR text on the same image element. On a ParseBench chart page, 12 of 17 ground-truth tokens are in the OCR text only, and they are missing from every chunk. Chunk recall is 0.29, while `GetText()` on the same document scores 1.00.
- `ImageAlternativeTextEnricher` silently produced zero captions with a local VLM: the batch prompt with a `string[]` schema returns the wrong count, and the result is dropped with only a log entry.

## Decision

**Recommended, awaiting owner sign-off:** **P1**. When an image element has both a caption and OCR text, emit both (a one-line change in `GetSemanticContent`). P3 is a Preview 3 candidate because it needs chunker work.

## Consequences

- Phase C adds: `ImageAlternativeTextEnricher` asks for one image per call (or an index-keyed object schema), and surfaces un-enriched images instead of only logging.
- Hosted-model enricher behavior is unverified until the cloud run.
