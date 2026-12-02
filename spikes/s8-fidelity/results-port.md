### S8 fidelity: port

Recall = distinct source words found in the final chunks. HeaderChunker with MaxTokensPerChunk=4000, so losses come from the reader.

| Fixture | Shape from | Outcome | Chunks | Recall | Missing words |
|---|---|---|---|---|---|
| nested-list | 7993 | ok | 1 | 33.3% | elevator beside gate seven braille signage near ramp |
| ordered-list | 7993 | ok | 1 | 76.9% | 1 2 3 |
| code-block | 7993 | ok | 0 | 0.0% | api var fare fares calculate zone |
| html-block | 7993 | ok | 0 | 0.0% | notice service suspended sunday evenings |
| math-block | 7993 | ok | 0 | 0.0% | formula fare base zones times rate |
| task-list | 7982 | **NotSupportedException**: Inline type 'TaskList' is not supported. | - | 0% |  |
| table-empty-cell | 7956 | ok | 1 | 100.0% |  |
| autolink | 7788 | **NotSupportedException**: Inline type 'AutolinkInline' is not supported. | - | 0% |  |
| html-entity | 7788 | **NotSupportedException**: Inline type 'HtmlEntityInline' is not supported. | - | 0% |  |
| empty-file | S4 | **ArgumentException**: Argument is an empty string (Parameter 'markdown') | - | 0% |  |
| comment-only | S4 | ok | 0 | n/a (no words) |  |
| corpus/accessibility.md | - | ok | 1 | 100.0% |  |
| corpus/api.md | - | ok | 3 | 75.4% | accept application json route h2 time 14 40 status on h1 42 |
| corpus/fares.md | - | ok | 4 | 82.2% | can be paused once year up to 21 days must resumed at |
| corpus/incidents.md | - | ok | 1 | 94.9% | 1 2 3 |
| corpus/lost-property.md | - | ok | 1 | 100.0% |  |
| corpus/schedule.md | - | ok | 5 | 100.0% |  |


## OverlapTokens (dotnet/extensions#7825)

- HeaderChunker: MaxTokensPerChunk=60, OverlapTokens=20 → 8 chunks, 0/7 adjacent pairs overlap
- DocumentTokenChunker: MaxTokensPerChunk=60, OverlapTokens=20 → 11 chunks, 10/10 adjacent pairs overlap

## SemanticSimilarityChunker context length (dotnet/extensions#7297)

- nomic-embed-text: 7501-token paragraph → ok, 16 chunks, longest 513 tokens

