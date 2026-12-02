# S2 + S5 result: experimental surface and package shape

**Spikes:** S2 → A2 (Documents stage), S5 → A5 (`DocumentExtractionReader` package shape)
**Variants run:** `port` (Preview 2 ported onto main) and `v7904` (dotnet/extensions#7904's Documents/Extraction model). The Vb and Vc variants weren't repacked; the reasoning for them is below.
**How to reproduce:** `./s2-surface/s2.ps1` writes [results.md](results.md). The consumers compile with default settings: nothing suppressed, and C# experimental diagnostics are errors by default.

## S2: diagnostics matrix (Va = as-is)

| Consumer | What it does | port | v7904 |
|---|---|---|---|
| [classic.cs](classic.cs) | MarkdownReader + HeaderChunker + VectorStoreWriter + pipeline | none | **none** |
| [var-only.cs](var-only.cs) | `foreach (var s in doc.Sections) s.Elements.Count` | none | **EXTEXP0019 error** on `ExtractionDocumentSection.Elements` |
| [custom-chunker.cs](custom-chunker.cs) | pattern-matches paragraph elements | none | **EXTEXP0019 error** on `ExtractionDocumentTextElement` |
| [custom-reader.cs](custom-reader.cs) | builds sections and elements by hand | none | **EXTEXP0019 error** on `ExtractionDocumentSection` |
| [extraction.cs](extraction.cs) | `DocumentExtractionReader` + minimal client | n/a | **EXTEXP0019 + MEDE0001 errors** |

### What this means

- **The hypothesis was rejected for the hero path.** A Preview-1-style user (reader → chunker → writer) sees no diagnostic under Va. Per the decision rule, Va is not blocked by `classic.cs`.
- **It holds for every extensibility path.** Under v7904, anyone who reads or writes the document graph gets a compile error unless they suppress EXTEXP0019:
  - a custom chunker;
  - a custom reader;
  - an enricher that inspects elements;
  - even `var`/`foreach` over `Sections`.

  Using `var` doesn't help: the diagnostic fires on the first member access into a dev-stage type.
- **On port, nothing fires.** Preview-stage packages don't get an assembly-level `[Experimental]` attribute. So the Preview 1 → Preview 2 upgrade turns previously clean custom chunkers and readers into **build breaks**, on top of the source break from the element-model rename.
- **Extraction users need two suppressions** (EXTEXP0019 and MEDE0001). The extraction packages also ship **no concrete client**. `PlainTextExtractionClient` exists only as a README snippet, so every extraction user has to write a client or bring a provider package.

### Vb and Vc, reasoned from the stage mechanism

- **Vb** (Documents.Abstractions at `Stage=preview`) behaves like port: the assembly attribute isn't injected, so the matrix would be all-clear except MEDE0001 for extraction. Cost: the element model becomes a preview commitment, so it needs API review (dotnet/extensions#7963, dotnet/extensions#7991) first.
- **Vc** (MEDI's bridged members marked `[Experimental("EXTEXP0019")]`) gives the same matrix as Va, because `classic.cs` touches none of those members. It only moves the error from `.Elements` to `.Sections`. It adds annotation work without changing what users see, so it's **not worth doing**.

### A2 recommendation

1. **Ship Va unless Vb's API review lands in time.** If dotnet/extensions#7963 and dotnet/extensions#7991 are approved before code-complete, take **Vb**. It removes the upgrade build break for custom chunkers and readers.
2. **Under Va, document it as part of the release, not a footnote:**
   - the docs for custom readers, chunkers and enrichers show `<NoWarn>$(NoWarn);EXTEXP0019</NoWarn>` with a one-line explanation;
   - the migration guide calls out that Preview 1 extensibility code needs both the rename and the suppression.
3. **Package validation:** a preview package (DataIngestion.Abstractions) whose public signatures expose dev-stage types should be signed off explicitly in API review. This is a policy question, not a technical failure.

## S5: package closure (L1 as in dotnet/extensions#7904)

Dependency graph for the net10.0 group, same on port and v7904 except where marked:

```text
DataIngestion            -> AI, DataIngestion.Abstractions, Logging.Abstractions, VectorData.Abstractions 10.1.0,
                            ML.Tokenizers 1.0.1, DiagnosticSource, Numerics.Tensors
DataIngestion.Markdig    -> DataIngestion.Abstractions, Markdig.Signed 0.43.0
DataIngestion.Abstractions -> AI.Abstractions  (+ Documents.Abstractions on v7904)
Documents.Abstractions   -> AI.Abstractions                                           (v7904, 188 KB)
DataIngestion.DocumentExtraction -> DataIngestion.Abstractions, DocumentExtraction.Abstractions   (v7904, 112 KB)
DocumentExtraction.Abstractions  -> Documents.Abstractions                            (v7904, 123 KB)
DocumentExtraction       -> DocumentExtraction.Abstractions, DI.Abstractions, Logging.Abstractions (v7904, 144 KB)
```

- **For a Markdown-only user, v7904 adds exactly one package** (Documents.Abstractions, which depends only on AI.Abstractions). That's negligible.
- **L2 (reader folded into core)** would add only DocumentExtraction.Abstractions (abstractions-level, 123 KB). That technically meets the L2 rule, but it makes the preview core package depend on a second dev-stage package (MEDE0001), on top of EXTEXP0019.
- **Trim analysis** (`PublishTrimmed=true`, classic consumer, both variants): **1 warning**, the same on both variants. The trimmed app ran.
  - The warning is IL2026 on `VectorStoreExtensions.GetIngestionRecordCollection`: "not compatible with trimming … implement your own IngestionChunkWriter that uses … `GetCollectionDynamic()`".
  - File-based apps publish AOT by default, so **every hero-path `dotnet publish` of a file-based sample shows this warning**. This is a docs and sample item, not a blocker.
  - Native AOT itself wasn't exercised because the native toolchain isn't available here; trim analysis covers the same IL2xxx family.
- **Hero `#:package` count:**
  - Markdown hero: **5** (DataIngestion, DataIngestion.Markdig, a tokenizer data package, a store connector, an embedding provider).
  - Extraction hero: **7** under L1 (+ DataIngestion.DocumentExtraction + a client/provider package), or 6 under L2.

### A5 recommendation

- **Choose L1 for Preview 2**, the separate `Microsoft.Extensions.DataIngestion.DocumentExtraction` package, as in dotnet/extensions#7904.
  - It keeps the core package's closure and stage story unchanged.
  - It lets extraction carry its own `dev` stage, MEDE0001 and README.
  - It costs one extra `#:package` line.
- **Revisit L2** when DocumentExtraction reaches `preview`.
- **Ship-blocking gap regardless of layout:** there is no in-box `DocumentExtractionClient` implementation. The hero needs a real one (PdfPig, Azure Document Intelligence, or a VLM provider), shipped or linked as a sample, or else the "extraction" story has nothing runnable.

## API inconsistencies seen while writing the consumers

These go to the API review checklist:

- `HeaderChunker` and `IngestionChunkerOptions` live in the root namespace, while the Document, Section, Elements and SemanticSimilarity chunkers live in `.Chunkers`.
- Element roles on v7904 are strings (`"heading"`, `"pageHeader"`, …) with no constants type.
- v7904 changes processor collections from `IList<T>` to `List<T>`, which is a source break for anyone assigning a custom list.
- `IngestionChunk.SourceElements` (v7904) is a dev-stage type on a preview type, so touching it also trips EXTEXP0019.
