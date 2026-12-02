# S9: do dotnet/extensions#7963 and CommunityToolkit/AI#102 make a measurable difference?

The question: do these two PRs actually change what lands in the vector store and what the answer cites, or is their value only theoretical? Everything below comes from live runs. Numbers come from the files in this folder and from `../s6-hero/results-v7904-ctk102-subset.md`.

## Setup

- **MEDI variants:** `v7904` (Preview 2 port + #7904) and `v7963` (the same + #7963), packed locally (`s0-harness/pack.ps1`).
- **Providers:** CommunityToolkit main + CommunityToolkit/AI#102, packed as `1.0.0-spike.ctk102`. They are PdfPig (Docstrum), Azure Document Intelligence (`prebuilt-layout`), Azure Content Understanding (`prebuilt-layout` and the adapter default `prebuilt-document`), Mistral OCR, and a local VLM (`qwen2.5vl:3b`).
- **`reading.cs`:** 10 hard public ParseBench pages: charts, complex headers, dense tables, a 10-K, a form, headings, multi-column layout, a timetable and dense text. Each page is extracted **once** per provider, and the same `ExtractionDocument` is scored four ways:
  - **A**: the two-level loop app code writes today (`Sections` → `Elements` → text elements);
  - **E**: `ExtractionDocument.GetText()` (#7963);
  - **S** / **H**: the text MEDI actually puts in chunks (`SectionChunker` / `HeaderChunker`).

  The score is recall of ground-truth tokens. `S hash` is a hash of the chunk text, used to compare variants byte for byte.
- **`../s6-hero/s6.cs -Ctk ctk102`:** the S6 end-to-end hero (synthetic 6-page handbook, 12 questions, retrieval, answer, citation) with new rows that use #102's `PageRendering` and `ReplyDecoding`.
- **`truncation.cs`:** #102's `ThrowOnIncompleteReply`.

## dotnet/extensions#7963 (`GetText()` / `EnumerateContent()`)

Mean recall over the pages each provider extracted:

| Provider | A: app loop | E: `GetText()` | S: MEDI chunks | Chunks v7904 = v7963 |
|---|---|---|---|---|
| PdfPig | 0.81 | 0.81 | 0.81 | 10/10 identical |
| Document Intelligence | 0.06 | 0.85 | 0.78 | 8/9 identical; the dense table differs between calls, and a back-to-back rerun of both variants gave the same hash (1 page fails on both) |
| Content Understanding (`prebuilt-layout`) | 0.05 | 0.91 | 0.84 | 10/10 identical |
| Content Understanding (`prebuilt-document`, adapter default) | 0.91 | 0.91 | 0.91 | 10/10 identical |
| Mistral OCR | 0.76 | 0.76 | 0.76 | 7/10 identical; 3 table pages differ because the service is not deterministic (recall within 0.01; one returned 12 elements instead of 11) |

What this shows:

1. **#7963 closes a real gap, but in application code, not in MEDI.** For the two layout-rich providers, the loop that app code naturally writes recovers **5–6%** of the page. `GetText()` recovers **85–91%**. The structure (nested sections, tables, figures) is exactly what makes the naive loop fail. PdfPig, Mistral and CU `prebuilt-document` emit flat text, so the loop happens to work there.
2. **#7963 changes nothing that MEDI writes to the store.** Chunk text is byte-identical between v7904 and v7963 for 45 of 49 page × provider pairs, including all 20 PdfPig and CU `prebuilt-document` pairs. The 4 differences are cloud calls that returned different output: 3 Mistral table pages, plus the DI dense table, where a back-to-back rerun of both variants gave the same hash. Recall in chunks is the same on every page within 0.01. MEDI's chunkers already walk the whole tree. #7963's value is the **public, shape-independent API** for everyone who reads an `ExtractionDocument` outside the chunkers: samples, custom chunkers, enrichers, evaluators, debugging. That is real, but it is not a retrieval-quality win. Docs and GTM should say so.
3. **The remaining E − S gap is one MEDI bug, and #7963 makes it visible.** On the chart page, DI and CU-layout score E = 1.00 but S = 0.29. Of the 17 ground-truth tokens that sit only in the chart's OCR text, 12 are missing from every chunk. The image element has OCR `Text` (159 words) *and* `AlternativeText` (an 18-word caption). MEDI's projection takes `AlternativeText ?? Text` (`IngestionDocumentElementExtensions.cs:59`), so the OCR text is dropped. `GetText()` includes both. **Fix in MEDI before Preview 2:** project both (caption, then OCR text), or make the choice an option. This is the only page where S < E.
4. **Content Understanding's adapter default trades structure for recall.** `prebuilt-document` gives one flat Markdown element. It has the best naive-loop recall and keeps chart text (1.00), but it has no regions and no per-element pages (S6 finding 11). `prebuilt-layout` gives structure, and then needs #7963 and the image fix above.
5. **Found along the way. Neither is caused by #7963; both reproduce on v7904:**
   - **DI adapter crash on one complex header table:** `InvalidOperationException: A covered position must be edited through its anchor cell.` The CommunityToolkit DI adapter writes to a covered cell when DI reports overlapping spans. Related: CommunityToolkit/AI#95.
   - **`SectionChunker` / `HeaderChunker` throw at a 256-token budget** on 2–3 table-heavy pages per provider. A single table row or cell exceeds the budget. They succeed at 2048 (DI dense table: only at 32768). An ingestion pipeline with the samples' default budget fails these documents outright.
   - **Chunk `SourceElements` are heavily duplicated for split tables.** On PdfPig's dense table, each chunk cites the whole table: the cited source text is 35× the chunk text even counting leaves only (70× with containers). That makes source-based citations and highlights imprecise for tables. This feeds S6 finding 10 and A2.

## CommunityToolkit/AI#102 (VLM `PageRendering`, `ReplyDecoding`, `ChatOptions`, incomplete-reply check)

Same handbook, same images, same model, same 12 questions. The `PageRendering` callback yields the same page PNGs that the baseline row sends, so only the provider behavior differs.

| Run | Records | Page on record | Spans pages | Answer correct | Cites a page | Cites right page |
|---|---|---|---|---|---|---|
| Baseline: VLM on page images (no #102 options) | 6 | 0% | 0% | 100% | 42% | **0%** |
| #102 `PageRendering` on the PDF | 5 | **100%** | 80% | 100% | 100% | **42%** |
| #102 `PageRendering` + Markdown `ReplyDecoding` | 15 | **100%** | 0% | 92% | 100% | **100%** |
| Structured output on page images | 6/6 pages failed | – | – | – | – | – |
| Structured output + `PageRendering` | whole PDF failed | – | – | – | – | – |

What this shows:

1. **#102 fixes S6 finding 4 for PDFs.** Pages go from never on the record (0%) to always on the record (100%), and the share of answers citing the right page goes from 0% to 42%.
2. **Page numbers alone are not enough. Granularity matters, and `ReplyDecoding` supplies it.** With only rendering, each page is one text element. `HeaderChunker` then packs across page boundaries (80% of chunks span 2 pages; S6 finding 1). Decoding the reply as Markdown turns it into heading and paragraph elements, so chunks stay inside one page, and the share citing the right page goes from 42% to **100%**. Answer correctness slips by one question (11/12).
3. **Gap: there is no Markdown `DocumentExtractionClient` to pass to `ReplyDecoding`.** Neither CommunityToolkit, MEDI nor the samples ship one; #102's tests use a fake. This spike uses a 40-line decoder (ATX headings → `heading` elements, blank-line blocks → text). #102's best configuration therefore needs code that users don't have. **Follow-up:** ship a Markdown decoder (CommunityToolkit, or a MEDI `MarkdownReader` → `ExtractionDocument` bridge), and use it in the VLM sample.
4. **Plain images still get no page number.** Without `PageRendering`, the page is `new SourcePage(prefix, number)` and stays null in unstructured mode. Finding 4 remains for image inputs.
5. **Structured output is unchanged** (S6 finding 5: tables with both `cells` and `markdown`, and invalid JSON from a 3B model). With `PageRendering`, one bad page **fails the whole PDF** instead of one page. That is a fault-isolation regression worth a comment on #102.
6. **The incomplete-reply guard works, but it depends on the provider reporting a truthful finish reason** (`truncation.md`). Against the local OpenAI-compatible endpoint, `ChatOptions.MaxOutputTokens = 64` was ignored: the probe returned 280 tokens with finish reason `stop`, so the guard cannot fire there. When the reply carries finish reason `length`, the default (`ThrowOnIncompleteReply = true`) throws `InvalidDataException` with the "Increase ChatOptions.MaxOutputTokens" hint, and `false` returns the partial document. So the guard is useful against hosted models that honor the limit, and it is not proof against silent truncation.

## Verdict

| PR | Does it make a measurable difference? | Where |
|---|---|---|
| dotnet/extensions#7963 | **Yes for app code, no for MEDI chunks.** Naive-loop recall rises from 0.05–0.06 to 0.85–0.91 on DI and CU-layout; stored chunks are byte-identical. | Ship it as the reading API and use it in every sample. Don't market it as a retrieval-quality change. Pair it with the MEDI image-text fix, which is what actually changes chunks. |
| CommunityToolkit/AI#102 | **Yes, large.** VLM answers citing the right page go from 0% to 42% with `PageRendering`, and to 100% with Markdown `ReplyDecoding`. | Land it, plus a shipped Markdown decoder and per-page fault isolation. |

## Caveats

- Small samples: 10 ParseBench pages for reading and 12 questions on one synthetic 6-page document for #102. Directional, not benchmark claims.
- **A** is one reasonable naive loop. Its gap is specific to the structure each provider emits, so a recursive app-side walker would match E. #7963's value is that nobody has to write that walker or keep it in sync with new element types.
- VLM rows use one small local model (`qwen2.5vl:3b`). Model replies are cached by request hash (`../s6-hero/model-outputs.json`). Rendered and baseline rows send identical page images.
- Cloud services are not deterministic between calls (Mistral, and DI chunking on one dense table). Identical-hash comparisons were rerun where they differed.
