# S7 vehicle dry run: result

Status: **done**. The tree was built and tested locally on a spike branch that is never pushed.

## Question

Can Preview 2 ship by merging `main` into `data-ingestion-preview2`, or do we need a different vehicle?

## Answer

**Port the MEDI diff onto `main`; don't merge `main` into the branch.** The port is small and mechanical, and the result builds and passes tests.

## Evidence

### 1. One-step merge (read-only `git merge-tree`)

- `data-ingestion-preview2` forked from `main` at dotnet/extensions#7309. Since then `main` has about 384 commits and the branch 14.
- Merging `main` into the branch gives **142 conflicts**. **Only 4 of them are in MEDI**:
  - `VectorStoreWriterOptions.cs`
  - 3 writer test files
- The other 138 come from the branch's housekeeping commits (dotnet/extensions#7555, dotnet/extensions#7583, dotnet/extensions#7560): eng/infra, VectorData add/add, templates and MEAI files.
- Replaying the branch commits one at a time cascades into conflicts, so a commit-by-commit replay is not cheaper.

### 2. Port onto `main` (built and tested)

Recipe:

1. Branch from `main`.
2. Do a 3-way merge of each MEDI file: base = merge-base, ours = `main`, theirs = branch. This covers `src/Libraries/Microsoft.Extensions.DataIngestion*` and `test/Libraries/Microsoft.Extensions.DataIngestion*`.
3. **5 files conflicted**: `VectorStoreWriter.cs`, `VectorStoreWriterOptions.cs` and 3 writer tests.
   - All 5 resolve to the branch version.
   - The branch had already absorbed `main`'s pagination/test-hang fixes and the CommunityToolkit connector swap through its earlier merge-main.
4. Bump `MicrosoftExtensionsVectorDataAbstractionsVersion` from 9.7.0 to **10.1.0**. The branch's Guid auto-key support needs it.
5. Apply `main`'s xUnit v3 migration to 1 branch-only test (`ConditionalFact` → `Fact`, drop `Microsoft.TestUtilities`).
6. Leave out the branch's AIChatWeb template/snapshot changes and pipeline YAML (see [Deferred](#deferred)).

Result: 50 files changed vs `main` (+1335 / −475). It builds with 0 errors.

| TFM | Passed | Skipped | Failed |
|---|---|---|---|
| net8.0 | 132 | 11 | 0 |
| net10.0 | 132 | 11 | 0 |
| net11.0 | 132 | 11 | 0 |
| net472 | 122 | 11 | 0 |

The skips are MarkItDown tests that need the external `markitdown` tool. They are skipped on `main` too.

### 3. Open PRs replayed onto the port

Each PR's MEDI-only diff was applied to the port separately. Template/snapshot files were excluded, as in the port.

| PR | Title | Applies | Build | net10.0 | net472 |
|---|---|---|---|---|---|
| dotnet/extensions#7488 | Extend IngestionPipeline to support processing documents without a file system reader | clean | ✅ | 133 / 11 skip / 0 fail | 123 / 11 / 0 |
| dotnet/extensions#7454 | Decouple IngestionDocumentReader from IngestionPipeline constructor | clean | ✅ | 133 / 11 / 0 | 123 / 11 / 0 |
| dotnet/extensions#7904 | Integrate shared Documents while retaining IngestionDocument | 3 test files: using-lines only (xUnit v3); 1 delete/modify (`ValueStringBuilder.cs`, deleted by the PR) | ✅ | 216 / 11 / 0 | 206 / 11 / 0 |

dotnet/extensions#7904 needs no project changes on `main`. `main` already contains `Documents.Abstractions` and `DocumentExtraction.Abstractions` as in-repo projects, and the MEDI projects already reference them with `ProjectReference`.

### 4. The PRs don't compose: key finding

Merging any two of the three PRs conflicts in `IngestionPipeline.cs`:

| Pair | Conflicts |
|---|---|
| dotnet/extensions#7904 + dotnet/extensions#7488 | `IngestionPipeline.cs` |
| dotnet/extensions#7904 + dotnet/extensions#7454 | `IngestionPipeline.cs`, Markdig and MarkItDown READMEs |
| dotnet/extensions#7488 + dotnet/extensions#7454 | `IngestionPipeline.cs`, `IngestionPipelineTests.cs` |

These conflicts aren't textual noise. The PRs give **competing answers to the same API question**: where the reader lives, and how a caller sends an already-parsed document through the pipeline.

| | Reader lives in | Document entry point | File ingestion without a reader |
|---|---|---|---|
| dotnet/extensions#7904 | constructor (optional; a new readerless constructor is added) | `Task<IngestionDocument> ProcessAsync(IngestionDocument)` | throws `InvalidOperationException` |
| dotnet/extensions#7488 | per-call parameter of the file/directory overloads (removed from the constructor) | `Task<IngestionDocument> ProcessAsync(IngestionDocument)` (activity `ProcessDocument`) | not possible (compile-time) |
| dotnet/extensions#7454 | per-call parameter of the file/directory overloads (removed from the constructor) | `IAsyncEnumerable<IngestionResult> ProcessAsync(IAsyncEnumerable<IngestionDocument>)` (streaming) | not possible (compile-time) |

dotnet/extensions#7488 and dotnet/extensions#7454 agree on where the reader lives and differ only in the shape of the document entry point (single vs streaming), so they could be combined. dotnet/extensions#7904 takes the opposite position on the reader.

That is exactly decision **A1 (pipeline shape)**. **Pick one shape first, then land at most one of these PRs and rebase the others' remaining value onto it.** S1 provides the evidence for that choice.

## Recommendation

1. **Vehicle:** open one "port MEDI Preview 2 onto main" PR using the recipe above. Retire `data-ingestion-preview2` as the release vehicle after the port lands.
2. **Sequence:**
   1. port;
   2. A1 decision (S1);
   3. land the chosen pipeline-shape PR;
   4. land dotnet/extensions#7904, rebased onto the chosen shape;
   5. close or rebase the rest.
3. **Review focus:** the 5 hand-resolved writer files and the VectorData 10.1.0 bump. The bump affects other consumers in the repo, so check its package closure in S5.

## Deferred

- **AIChatWeb template changes.** Templates pin published package versions, so they move after a preview ships. Tracked in D2.
- **ApiChief diff** of the ported tree vs the published 11.0.1-preview.1. Folded into S2.
- **net9.0** was built but not run on its own. CI covers it.
