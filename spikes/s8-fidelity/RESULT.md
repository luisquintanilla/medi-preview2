# S8 — Reader and chunker fidelity: RESULT

**Question:** Does what goes into `MarkdownReader` come out in the chunks? Which open issues are real, which open PRs fix them, and what blocks a "Grounded by default" story?

**Method:** [`s8.cs`](s8.cs) reads 11 single-shape fixtures plus the Harbor Line corpus. It chunks with `HeaderChunker` at `MaxTokensPerChunk=4000`, so any loss comes from the reader. Recall is the share of distinct source words (after stripping Markdown syntax) found in the final chunks. Two extra probes cover `OverlapTokens` (dotnet/extensions#7825) and `SemanticSimilarityChunker` on a long paragraph (dotnet/extensions#7297). Embeddings use local Ollama (`nomic-embed-text`).

**Variants:** `v0` (Preview 1 as shipped), `port` (main + port), `v7904` (port + dotnet/extensions#7904), `p7994` (port + open PR dotnet/extensions#7994, cherry-picked cleanly).

Raw output: [`results-v0.md`](results-v0.md), [`results-port.md`](results-port.md), [`results-v7904.md`](results-v7904.md), [`results-p7994.md`](results-p7994.md).

## Shapes

| Fixture | Issue shape | v0 | port | v7904 | p7994 |
|---|---|---|---|---|---|
| nested list | dotnet/extensions#7993 | 33.3% (children dropped) | 33.3% | 33.3% | **100%** |
| ordered list | dotnet/extensions#7993 | 76.9% (markers lost) | 76.9% | 76.9% | **100%** |
| fenced code block | dotnet/extensions#7993 | **0 chunks, reported ok** | same | same | **100%** |
| HTML block | dotnet/extensions#7993 | **0 chunks, reported ok** | same | same | **100%** |
| math block | dotnet/extensions#7993 | **0 chunks, reported ok** | same | same | **100%** |
| task list | dotnet/extensions#7982 | `NotSupportedException` | throws | **100%** | throws |
| autolink | dotnet/extensions#7788 | `NotSupportedException` | throws | **100%** | throws |
| HTML entity | dotnet/extensions#7788 | `NotSupportedException` | throws | **100%** | throws |
| table, empty cell | dotnet/extensions#7956 | 100% | 100% | 100% | 100% |
| empty file | — | `ArgumentException` | throws | throws | throws |
| comment only | — | 0 chunks, ok | 0 chunks | 0 chunks | 1 chunk |

v7904 and p7994 fix disjoint sets. Neither alone is enough; together they cover every shape except the empty file.

## Corpus

| Doc | v0 / port / v7904 | p7994 | Cause |
|---|---|---|---|
| api.md | 75.4% | **100%** | fenced code blocks dropped |
| fares.md | 82.2% | **100%** | nested list dropped |
| incidents.md | 94.9% | **100%** | list markers dropped |
| other 3 docs | 100% | 100% | — |

**Golden q2** ("How long can a monthly ticket be paused?" → "21 days") lives in a nested list item in `fares.md`. On v0, port and v7904 the text never reaches a chunk, so no retriever or model can answer it. On p7994 it does. This is the single most quotable before/after for the blog: *the same question goes from unanswerable to answerable with no user code change.*

## Chunkers

- **dotnet/extensions#7825 confirmed.** `HeaderChunker` ignores `OverlapTokens` (0/7 adjacent pairs overlap at 60/20). `DocumentTokenChunker` honors it (10/10). Same on every variant.
- **dotnet/extensions#7297 not reproduced** on Ollama's OpenAI-compatible endpoint: a 7501-token paragraph through `SemanticSimilarityChunker` succeeded (16 chunks). **Hosted, also not reproduced:** Azure OpenAI `text-embedding-3-small` and `text-embedding-3-large` both succeeded on the same paragraph (16 chunks, longest 512 tokens). Set `SPIKE_ENDPOINT` to run the probe against a hosted endpoint. Ask the issue author for a repro before spending more time on it.
- Longest semantic chunk is 513 tokens on port/p7994 versus 512 on v7904 with `MaxTokensPerChunk=512` — a likely off-by-one that dotnet/extensions#7904 fixes.

## Not tested

- MarkItDown-produced shapes (dotnet/extensions#7618, dotnet/extensions#7672): tool not available here.
- Non-Markdown readers.

## Verdict

Decision rule from the plan: < 99% recall on Markdown is a Phase C blocker.

**Blockers for Preview 2 (must merge):**
1. dotnet/extensions#7994 — nested lists, ordered-list markers, code/HTML/math blocks. Silent loss, reported as success. Breaks golden q2.
2. dotnet/extensions#7904 (or dotnet/extensions#7983 + dotnet/extensions#7788) — task lists, autolinks, entities throw on ordinary GitHub Markdown.

**Should fix:**
3. Empty file throws `ArgumentException`; an empty document should yield zero chunks.
4. dotnet/extensions#7825 — `HeaderChunker` overlap, or document that only `DocumentTokenChunker` honors `OverlapTokens`.

**Known issues for release notes (if not fixed):** item 3, item 4, and the semantic-chunker off-by-one if dotnet/extensions#7904 slips.

**Theme impact:** "Grounded by default" is not credible on Preview 1 behavior — a quarter of an API doc and the answer to a basic fares question vanish without an error. With items 1 and 2 merged, the whole sample corpus round-trips at 100%.
