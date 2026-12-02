# S3 — Image projection (caption vs OCR): RESULT

**Question:** When an image element has both a caption (`AlternativeText`) and OCR text (`Text`), what should reach the chunk?

**Method:** [`s3.cs`](s3.cs), variant v7904, local only.

- The Harbor Line corpus is read with `MarkdownReader`. In `accessibility.md`, the route-map image element plus a second, figure-only image ([`pier-facilities.png`](../corpus/images/pier-facilities.png)) get a caption and OCR. The second image's facts appear nowhere in the text.
- Captions and OCR come from `qwen2.5vl:3b` and are cached in [`model-outputs.json`](model-outputs.json), so the numbers are reproducible. Chunking uses `HeaderChunker` at 256 tokens. Retrieval uses `nomic-embed-text`.
- Buckets:
  - **body**: the 12 shared golden questions;
  - **figure-OCR**: 5 questions answerable only from image pixels;
  - **caption**: 3 "find the image" questions.
- Metrics are recall@5 / MRR@10. A hit requires all required strings in one chunk.

Raw output: [`results-v7904.md`](results-v7904.md).

## Results

| Projection | Body (12) | Figure-OCR (5) | Caption (3) | Chunks |
|---|---|---|---|---|
| author alt only (today's Markdown path) | 91.7% / 0.88 | **0% / 0.00** | 100% / 0.83 | 16 |
| P0 `AlternativeText ?? Text` (current code) | 91.7% / 0.92 | **60% / 0.37** | 100% / 0.78 | 16 |
| **P1 caption + OCR** | 91.7% / 0.83 | **100% / 0.90** | 100% / 0.67 | 17 |
| P2 `OCR ?? caption` | 91.7% / 0.92 | 100% / 0.63 | 100% / 0.83 | 16 |
| P3 dedicated image chunk | 91.7% / 0.92 | 100% / 0.90 | 100% / 0.83 | 17 |
| P4 caption in chunk, OCR in metadata | 91.7% / 0.92 | 100% / 0.90* | 100% / 0.78 | 16 |

\* P4 counts metadata as visible to the answering model. Retrieval never sees the OCR, so this depends on the caption happening to be good enough to retrieve the chunk.

Body recall is identical on every projection. The miss is q2, the nested-list loss from S8, which dotnet/extensions#7994 fixes. P1 moves q5 and q8 from rank 1 to rank 2. No chunk exceeds the budget.

## Findings

1. **The current rule (P0) loses figure facts.** When the enricher has run, the caption wins and the OCR is discarded. Captions are summaries: on the facilities table, the caption dropped both kiosk names (f2 and f3 unanswerable). It also **hallucinated** "All piers have toilets, except Gull Island", but Saltmarsh has none. The OCR was a 100% exact transcription for both images. For a "grounded" story, the verbatim text must not be thrown away in favor of a model's paraphrase.
2. **`ImageAlternativeTextEnricher` silently produced nothing with a local VLM.** [`probe-enricher.cs`](probe-enricher.cs) replays its exact call:
   - `GetResponseAsync<string[]>` with "for each of the following images…".
   - `qwen2.5vl:3b` reads the `string[]` schema as "list the text in the image" and returns 8 strings for 1 image.
   - With 2 images it describes only the first.
   - The count check fails, and the result is dropped with only a log entry, so the pipeline reports success with zero captions.
   - This happened at both `BatchSize` 20 and 1.
   - **Hosted models comply.** The same probe against Azure OpenAI `gpt-4.1-mini` and `gpt-4.1` returned exactly one caption per image, with 1 and with 2 images. So the dropped captions are a small-local-VLM problem.
   - The hosted captions back finding 1: `gpt-4.1-mini`'s caption of the facilities table again left out the kiosk names, while `gpt-4.1`'s reproduced the whole table. Caption quality depends on the model, so P1 (keep the OCR too) is still needed.
   - Either way, the failure mode is silent, which conflicts with "nothing silently dropped".
3. **Duplication is real but harmless here.** 95.5% of the route map's OCR words already appear in the body text. P1 adds them to the same chunk, which caused the two small rank shifts above and no recall loss.

## Decision (A3)

The plan's rule: maximize figure-OCR recall with no more than a 2-point body-recall drop, and take the simplest variant on a tie.

- P1, P2, P3 and P4 all reach 100% figure recall with no body-recall drop.
- On MRR, P1, P3 and P4 tie at 0.90; P2 trails at 0.63.
- **P1 is the simplest**: a one-line change in `GetSemanticContent` that emits `caption + "\n\n" + OCR` when both exist, otherwise whichever exists.

**Recommendation: P1 for Preview 2.** P3 had the best numbers overall (no body MRR cost), but it needs chunker changes. Keep it as a Preview 3 option.

**Also for C2/C3:**
- Make `ImageAlternativeTextEnricher` robust. Ask for one image per call, or for an object array keyed by index.
- Surface un-enriched images in the result (count or metadata) instead of only logging.
- Add a unit case: a model returning N≠1 strings for one image must not be silently accepted as zero captions.

**Caveats:**
- The sample is small: 2 synthetic images, 5 figure questions. The P0 to P4 scoring used one 3B VLM; the hosted models ran only the enricher probe.
- OCR came from a VLM prompt, not a dedicated OCR provider. S6 later showed Document Intelligence returns exact text with regions on the PDF, but the P0 to P4 scoring was not rerun with it.
