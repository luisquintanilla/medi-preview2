# T: Theme wording

- **Status:** Proposed
- **Evidence:** spike S6 (see `spikes/` and [plan.md](../plan.md), Phase A)
- **Deciders:** owner, with dotnet/extensions maintainers for public API

## Question

Does the hero end-to-end sample prove the "Grounded" promise (any document → a cited answer, every chunk traceable to its source), and what wording do we ship?

## Options under test

- "Grounded by default."
- "From any document to a cited answer."
- Revised wording based on S6 findings.

## Evidence

Spike S6, [RESULT.md](../spikes/s6-hero/RESULT.md). One 6-page PDF, 12 golden questions, local models for retrieval and answers. Cloud providers ran against throwaway Azure resources.

| Pipeline | Page on record | Answer cites the right page |
|---|---|---|
| PdfPig defaults + HeaderChunker | 100% | 58% (chunks span pages) |
| PdfPig defaults + SectionChunker | 100% | 92% (region is the whole page) |
| **PdfPig Docstrum + SectionChunker** | 100% | **100%**, with a tight highlight box |
| **Azure Document Intelligence**, either chunker | 100% | **100%**, answer block located 100% |
| Mistral OCR + SectionChunker | 100% | 100%, but no regions |
| Content Understanding (CommunityToolkit adapter) | every chunk spans all pages | 75%, no regions |
| VLM provider | 0% | 0% (no page numbers) |

- The hero is 25 lines; store to cited answer is 14.
- Two providers deliver the full promise: PdfPig (with the right settings) and Document Intelligence (out of the box). "Any provider" doesn't hold: Mistral is page-only, and the Content Understanding and VLM adapters lose granularity.
- Empty retrieval produced a hallucinated citation, so samples need a no-sources guard.

## Decision

**Recommended, awaiting owner sign-off:**
- Theme name: **"Grounded by default."**
- Tagline: **"Every chunk knows where it came from: the page, and the region on that page, with providers that report layout."** Examples in copy: PdfPig (local) and Azure Document Intelligence (cloud).
- Retire "From any document to a cited answer" and "any provider" claims.

## Consequences

- The hero uses PdfPig with Docstrum and `SectionChunker`, and guards against empty retrieval. A one-line swap to Document Intelligence is the cloud variant and needs no other change.
- The "Any document" pillar becomes "Bring your extractor": swap providers with one line, and citations carry over when the provider reports layout.
- Docs say which chunkers keep page boundaries; no chunker is page-aware today.
- Docs include a provider table (pages, regions) so readers know what each extractor delivers.
