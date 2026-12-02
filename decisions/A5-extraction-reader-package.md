# A5: Package shape for DocumentExtractionReader

- **Status:** Proposed
- **Evidence:** spike S5 (see `spikes/` and [plan.md](../plan.md), Phase A)
- **Deciders:** owner, with dotnet/extensions maintainers for public API

## Question

Which package should ship `DocumentExtractionReader`, the bridge from `DocumentExtractionClient` to MEDI?

## Options under test

- Microsoft.Extensions.DataIngestion.
- Microsoft.Extensions.DocumentExtraction.
- A new bridge package.

## Evidence

Spike S5, [RESULT.md](../spikes/s2-surface/RESULT.md) (S5 section), and S6, [RESULT.md](../spikes/s6-hero/RESULT.md).

- L1 (a separate `Microsoft.Extensions.DataIngestion.DocumentExtraction` package at `dev` stage with MEDE0001, as in dotnet/extensions#7904) keeps the core package free of the extraction closure.
- No runnable `DocumentExtractionClient` ships in the box. The S6 hero needed a CommunityToolkit provider, and those packages are **not on NuGet**; the spikes packed them locally.
- Binary compatibility with the CommunityToolkit providers is fine (Abstractions 11.0.0.0 on both sides).

## Decision

**Recommended, awaiting owner sign-off:** **L1**. Revisit L2 (fold into DataIngestion) once DocumentExtraction reaches `preview`.

## Consequences

- **Launch dependency:** at least one CommunityToolkit extraction provider (PdfPig) must be published to NuGet before the hero sample and blog ship. Phase G4 tracks it.
- CommunityToolkit follow-ups to file: Docstrum as the PdfPig default segmenter, and page numbers from the VLM provider.
- Extraction docs show the MEDE0001 suppression.
