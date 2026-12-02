# S7 vehicle dry run: preliminary result

Status: **preliminary** (read-only `git merge-tree` probes; nothing built yet).

## Facts

- `data-ingestion-preview2` forked from `main` at dotnet/extensions#7309 (Feb 2026). Since then `main` has gained about 384 commits and the branch 14.
- Merging `main` into the branch in one step gives **142 conflicts**, but **only 4 are in MEDI**:
  - `src/Libraries/Microsoft.Extensions.DataIngestion/Writers/VectorStoreWriterOptions.cs`
  - `test/.../Writers/InMemoryVectorStoreWriterTests.cs`
  - `test/.../Writers/SqliteVectorStoreWriterTests.cs`
  - `test/.../Writers/VectorStoreWriterTests.cs`
- The other 138 come from the branch's own housekeeping commits (dependency update dotnet/extensions#7555, merge-main dotnet/extensions#7583, template pin dotnet/extensions#7560): eng/infra, VectorData add/add, templates and MEAI files. None of them is MEDI feature work.
- Every change `main` made to MEDI since the fork is cross-cutting: the xUnit v3 migration, swapping the SemanticKernel connectors for CommunityToolkit, removing CHANGELOG files, docs fixes, TFM/package conditions, and the pagination/test-hang fixes the branch already backported.
- Replaying the branch commits one at a time onto `main` cascades into conflicts (the writer was touched by 6 commits), so a commit-by-commit replay is *not* cheaper.

## Preliminary recommendation

Switch the vehicle from "merge main into the branch" to **"port the MEDI diff onto main"**:

1. Branch from `main` and check out the branch's versions of the MEDI paths (`src/Libraries/Microsoft.Extensions.DataIngestion*`, `test/Libraries/Microsoft.Extensions.DataIngestion*`), about 55 files.
2. Hand-resolve only the 4 writer files against `main`'s xUnit v3 and CommunityToolkit changes.
3. Drop the branch's infra commits; `main` already has newer versions.
4. Land the open MEDI PRs (dotnet/extensions#7488, dotnet/extensions#7904, and others) on top, targeting `main`.

## Still to prove (full S7)

- [ ] The ported tree builds and the MEDI tests pass on `main` (net8.0/net10.0).
- [ ] The 4 resolved files are reviewed by DataIngestion maintainers.
- [ ] The open PRs rebase cleanly on top of the port.
- [ ] ApiChief diff of the ported tree vs the published 11.0.1-preview.1.
