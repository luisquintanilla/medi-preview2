# A2: Experimental surface and Documents stage

- **Status:** Proposed
- **Evidence:** spike S2 (see `spikes/` and [plan.md](../plan.md), Phase A)
- **Deciders:** owner, with dotnet/extensions maintainers for public API

## Question

Which stage should Documents.Abstractions and DocumentExtraction ship at alongside DataIngestion Preview 2, and how much experimental surface do consumers see?

## Options under test

- Keep both at `dev`, so consumers see the experimental diagnostics (EXTEXP0019, MEDE0001).
- Promote Documents.Abstractions to `preview` together with DataIngestion.
- Promote both to `preview`.

## Evidence

Spike S2, [RESULT.md](../spikes/s2-surface/RESULT.md). Consumers compiled with default settings.

- The Preview-1-style path (reader → chunker → writer) shows **no diagnostic** under any variant.
- Under dotnet/extensions#7904 (Va), **every extensibility path** fails with EXTEXP0019: custom chunker, custom reader, an enricher that inspects elements, even `foreach` over `Sections`. Extraction users also need MEDE0001.
- Vb (Documents.Abstractions at `preview`) removes the assembly-level attribute, so the matrix would be all clear except MEDE0001. Its cost is an API-review commitment on dotnet/extensions#7963 and dotnet/extensions#7991.
- Vc (annotate bridged members) gives the same user experience as Va and isn't worth doing.
- The value of dotnet/extensions#7963 was measured in S9 ([RESULT.md](../spikes/s9-pr-evidence/RESULT.md)). The two-level loop that app code writes recovers 5–6% of a page from Document Intelligence and Content Understanding (`prebuilt-layout`); `GetText()` recovers 85–91%. MEDI's own chunks are byte-identical with and without it. So #7963 is the reading API for app code, samples and custom components, and it doesn't change retrieval quality. That is the API Vb commits to.

## Decision

**Recommended, awaiting owner sign-off:**
1. Take **Vb** if dotnet/extensions#7963 and dotnet/extensions#7991 clear API review before code-complete. Otherwise ship **Va**. Skip Vc.
2. API review explicitly signs off on a preview package exposing dev-stage types in public signatures.

## Consequences

- Under Va, the docs for custom readers, chunkers and enrichers show `<NoWarn>$(NoWarn);EXTEXP0019</NoWarn>` with a one-line reason. The migration guide says Preview 1 extensibility code needs both the rename and the suppression.
- Code-complete date gates the Va/Vb choice; the C2 PR is written so the stage flip is a one-line change.
- **From S6 (cloud run):** `chunk.SourceElements` mixes the leaf elements whose text is in the chunk with context elements (heading context, enclosing sections). Document Intelligence's document-level section spans every page, so citing from all sources reports pages 1 to 6. API review should consider separating content sources from context sources. At minimum, docs and the F1 sample cite from leaf elements only. Region units also differ by provider (inches vs PDF points), so document or normalize them.
