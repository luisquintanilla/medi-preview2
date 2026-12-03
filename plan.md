# MEDI Preview 2: "Grounded by default" ship plan

**Target:** January 2027 monthly release of dotnet/extensions. Packages ship as `-preview`. The `data-ingestion-preview2` branch is merged into `main` and ships with the monthly train.
**Decisions confirmed:** Theme is *Grounded*. Vehicle is *merge-main*. DataRetrieval is deferred to Preview 3. Documents follow-ups in scope are #7963 and #7991.

> Issue and PR numbers (#NNNN) refer to [dotnet/extensions](https://github.com/dotnet/extensions) unless noted. The target date is a goal, not a commitment. **Owner:** the repo owner. Execution is assisted by GitHub Copilot: "I" means the agent, and "you" means the owner. Every stage ends at a checkpoint where the owner decides.

---

## 0. What this plan is

This document is the **ship plan for MEDI Preview 2**, covering Phases A–H: engineering, docs, samples and go-to-market. It is **not** just a spike plan. Spikes are only the first stage, and they exist so that every later stage builds on tested decisions instead of guesses.

Execution is **staged, with an owner decision between stages.** No stage starts until the owner approves the previous checkpoint.

### Shared durable home (Stage 0, first thing after approval)
- **Public repo `luisquintanilla/medi-preview2`** (name can change) becomes the team's **single source of truth**. Working copies elsewhere are mirrors.
  - Everything in it is already public: PRs, issues, NuGet packages and open-source providers.
  - Anyone can read it and open issues. Collaborators with write access are your choice.
  - Add an MIT `LICENSE` for the code, and a README note that this is a working space, not official product documentation or a support channel.
- **Layout:**

  ```
  README.md              status dashboard: theme, current stage, decided/open table, links
  plan.md                this plan (living)
  decisions/             one short ADR per decision: A1–A5 plus theme wording
                         (context, options, evidence link, decision, decider, date)
  spikes/                S0 harness: Directory.Build.* guards, SpikeKit/, golden.jsonl,
    corpus/fetch.ps1     downloads redistributable docs; only small, licensed files are committed
    s1-…/ … s8-…/        variant .cs files + RESULT.md each
  content/               stage-3 drafts until published: blog, release notes, standup outline,
                         social script, ecosystem asks (generic until agreed)
  ```

- **Tracking:** one GitHub issue per todo in this repo.
  - Labels: `stage-1` … `stage-4` and `phase-A` … `phase-H`. Each stage checkpoint is a milestone.
  - Issues are the tracker; the agent's working todo list is kept in sync with them.
- **Sensitivity gate.** The repo is public, so nothing internal or sensitive gets published.
  - **Safe first publish:** I create the repo **private**, push the first commit, and show you the full file list and the redaction report. It **becomes public only after you OK it.**
  - **Automated protection:**
    - GitHub secret scanning and push protection are turned on;
    - a pre-push secret scan runs (gitleaks);
    - `.gitignore` covers `.env`, `local.md`, `feed/`, worktrees, `bin/` and `obj/`.
  - **Never published:**
    - credentials, keys or service endpoints for Azure, Mistral or Ollama hosts (only environment-variable *names* are committed);
    - internal URLs and identifiers: internal Azure DevOps feeds and projects, official-build pipeline or run IDs, internal release-branch mechanics, internal `aka.ms`, Teams or SharePoint links;
    - machine paths, user names, and machine-specific workarounds (these stay in the git-ignored `local.md`);
    - personal data;
    - content of private conversations, plus partner outreach that partners haven't agreed to. `content/` holds only public-facing drafts, and partner asks are written generically until agreed.
  - **Allowed:** links to public PRs, issues and packages; public feeds such as dnceng `dotnet-public` and `globalcdn.nuget.org`; the target release month (stated as a target, not a commitment).
  - **Corpus:** only redistributable documents are committed, each with its license in `corpus/LICENSES.md`. Everything else is fetched by `corpus/fetch.ps1`.
  - **Every push:** I run the secret scan plus a grep for internal-URL and path patterns, and stop if anything matches.
  - **Secrets and credentials are a hard rule, with no exceptions:**
    - **No secret ever touches a file in the repo.** Spikes read keys only from environment variables or `dotnet user-secrets`, which live outside the repo. `SpikeKit` fails fast with the variable *name* when a key is missing, and never echoes the value.
    - **Outputs are scrubbed, not only code.** `SpikeKit`'s `RESULT.md` writer and logger redact the following before writing:
      - `api-key`, `Authorization`, `Ocp-Apim-Subscription-Key` and SAS `sig=` values;
      - bearer tokens;
      - connection strings;
      - endpoint host names, replaced with `<endpoint>`.
      
      Raw HTTP traces and telemetry exports stay in git-ignored folders. Screenshots and recordings go into `content/` only after a manual check.
    - **History is checked, not only the latest commit.** Before the repo goes public, gitleaks scans **all history**. A secret found in history means **rotating the key first**, then rewriting history. A finding blocks going public; nothing is waived.
    - **Least privilege for spike services:** separate, low-quota spike resources or keys where possible, deleted or rotated after Stage 1.
- **Update rule:**
  - I push after every spike result and every stage checkpoint, with commits like `stage-1: S3 result`.
  - Decisions are made only through ADRs in `decisions/`, so the history doubles as the decision log.
- **Public tracking issue in dotnet/extensions:** "[Tracking] Data Ingestion Preview 2".
  - It is **engineering only**: PRs, blocker bugs and API-review status, linked to milestone #89.
  - It links to the `medi-preview2` repo for the evidence (spike results, ADRs). Launch and marketing details stay in the repo, not in the tracking issue.
  - It opens **after the Stage 1 decision review**, so it lists only the winning PRs. You approve the text before I post it, and I update it at each Stage 2 checkpoint.

| Stage | What I do | What you get | Where it lands | Checkpoint |
|---|---|---|---|---|
| **0. Home** | Create the repo (private first), push the plan, the README dashboard and one issue per todo, then run the sensitivity gate | A public link to share with the team | `medi-preview2` (public after your OK) | **You review the redaction report and make it public.** You choose collaborators. |
| **1. Evidence** (Phase A) | Run S7 → S0 → S1–S8, real code against real PR heads | One `RESULT.md` per spike, plus a **decision brief**: a recommendation for A1–A5 and the theme wording, each with its evidence table, written as draft ADRs | `medi-preview2/spikes` and `decisions/`. No dotnet/extensions changes. | **You decide A1–A5 and the theme** (ADRs accepted). I draft PR comments and the public tracking issue; you approve them before I post. |
| **2. Engineering** (Phases B–D1) | Build the decided changes as PRs. Sequencing is below. | Green PRs with tests and API baselines | dotnet/extensions | **You or the team review and merge.** I fix CI and address review comments. |
| **3. Content** (Phases E, F, G1–G2) | Draft READMEs, Learn articles and the migration guide. Build the hero sample (grown from S6), the SQL sample and the samples-repo update. Draft the blog post and release notes. | Draft PRs and documents ready for review | dotnet/extensions READMEs, dotnet/docs, dotnet/ai-samples, the samples repo, `content/` | **You edit and publish.** |
| **4. Release** (Phase D3–D4) | Run the `release-manager` playbooks with you | The January release containing Preview 2 | The dotnet/extensions monthly release | **You and the release owner drive it.** |

**What only people can do** (I prepare the material and draft the asks):
- API review sign-off;
- agreement from the DataIngestion maintainers on the pipeline shape;
- merging PRs;
- providing cloud service access for the spikes (never committed; see the sensitivity gate);
- publishing the blog;
- partner outreach (G4), the standup (G3) and social posts (G5).

**How I treat other people's PRs:**
- **#7904** (yours): I update it directly.
- **#7488** (Copilot-authored in dotnet): I update it only if you approve that.
- **#7453 and #7454**: I draft close comments.
- **Community fixes** (#7994, #7983, #7788): I review and suggest changes. I don't push to them.
- **Gaps** (#7956, #7618, #7672, #7297, and #7825 unless the in-progress community fix lands first): I open new PRs.

**Stage 2 PR sequence** (adjusted by the decision log):
1. MarkdownReader fixes and #7963/#7991 on `main` (B2, B3).
2. Sync `main` into the branch, following the recipe from S7 (B1).
3. #7488 (C1).
4. #7904 rebase, including the A2, A3 and A5 outcomes (C2).
5. Bug fixes confirmed by S8 (C3, C4).
6. API baselines and review package (C6).
7. Template updates (D2).
8. Merge the branch into `main` (D1).

**Stage 1 deliverable in one line:** within the S0–S8 scope caps, a decision brief that lets you answer A1–A5 and confirm or narrow the theme in one sitting. Every later stage depends on it.

---

## 1. Theme

> **From any document to a cited answer.**
> Use any extractor and any source with one pipeline. Every chunk can be traced back to its source.

Preview 1 was "here is a pipeline". Preview 2 is about **trust**. A RAG answer is only as good as your ability to show where it came from. Every capability in this release supports that claim.

| Pillar | Claim | What delivers it |
|---|---|---|
| **Any document** | Swap PdfPig ↔ Azure Document Intelligence ↔ Content Understanding ↔ Mistral ↔ VLM ↔ OfficeIMO with no pipeline changes | Shared `ExtractionDocument` graph (#7835) + `DocumentExtractionClient` (#7588) + `DocumentExtractionReader` / `IngestionDocument(id, ExtractionDocument)` (#7904) + CommunityToolkit/AI providers |
| **Any source** | Ingest from a database, CMS, API or in-memory content, not only from files | Readerless `IngestionPipeline.ProcessAsync(IngestionDocument)` (#7082, #7488, #7904) |
| **Traceable** | Each stored chunk knows its page, polygon, image source and contributing elements | `IngestionChunk.SourceElements`, `ExtractionDocumentSourceReference`, `IngestionDocumentImage.Source` (#7604), `VectorStoreWriter.CreateRecord` (#7904) |
| **Production-ready store** | Predictable records, keys, batching and incremental re-ingest | Non-generic `IngestionChunk` (#7557), `IngestionChunkVectorRecord` + `GetIngestionRecordCollection` (#7396), auto-generated Guid keys (#7423), no default storage names (#7426), batched upserts (#7279), `TokenCount` (#7264), `WriteAsync` contract (#7433) |
| **Portable semantics** | Chunkers behave the same whichever provider produced the doc | Complete traversal / `GetText` (#7963), well-known roles (#7991), chunker fixes |

**Hero demo, used in the blog, samples and standup:** one PDF goes through any of the five providers, then `IngestionPipeline`, then a vector store, then chat. The answer shows **citations with page number and a highlighted region**. Swap the provider with a single line and the citations still work.

---

## 2. Current state (verified)

- **Shipped on NuGet:** `Microsoft.Extensions.DataIngestion*` `11.0.1-preview.1` (Stage=preview, built from `main`). Learn docs exist: `docs/ai/conceptual/data-ingestion.md`, `medi-library.md` and `quickstarts/process-data.md`.
- **`main` already has, all experimental:** `Microsoft.Extensions.Documents.Abstractions` (Stage=dev, EXTEXP0019), `Microsoft.Extensions.DocumentExtraction{,.Abstractions}` (Stage=dev, MEDE0001), and in-repo `Microsoft.Extensions.VectorData.Abstractions` (Stage=normal, includes AutoGenerated keys). DataIngestion on `main` still references the **MEVD 9.7.0 package**.
- **`data-ingestion-preview2` branch:** last commit was in July. It is **384 commits behind main**, `Versions.props` still says 10.8, and it uses the MEVD 10.1.0 package. It contains the unshipped breaking changes listed in the "Production-ready store" row above, and the templates and snapshots are already updated for them.
- **Open PRs → branch:**
  - #7904 bridges Documents into MEDI. It is **red because #7835 and #7588 aren't in the branch**. It also adds a readerless `ProcessAsync`.
  - #7488 adds a readerless pipeline and is Adam's preferred shape.
  - #7453 and #7454 are drafts of alternative shapes.
- **Open PRs → main:**
  - #7963: traversal.
  - #7994, #7983 and #7788: MarkdownReader fixes. They touch `MarkdownParser`, which #7904 rewrites.
  - #7789: template string keys for Azure AI Search. This conflicts with Guid keys.
  - #7508: DataRetrieval, deferred.
- **Ecosystem:**
  - CommunityToolkit/AI ships PdfPig, Mistral, VLM, Azure DI and Content Understanding providers, with skills.
  - OfficeIMO has a provider (EvotecIT/OfficeIMO#3818).
  - Samples repo: `luisquintanilla/dotnet-document-extraction-samples`, files 01–06.
  - Community video reader: #7927.
  - **dotnet/ai-samples has no MEDI sample.**

---

## 3. What's missing (gap analysis)

### Blockers (must fix to ship)
1. **Branch can't build #7904.** Sync `main` → `data-ingestion-preview2` to bring in Documents, Extraction, in-repo MEVD and the 11.x infra.
2. **Readerless API is decided three ways.** #7488, #7453/#7454 and #7904 all overlap. Pick one shape.
3. **Stage mismatch.** Preview-stage DataIngestion will expose dev-stage `ExtractionDocument*` types (EXTEXP0019). Every MEDI user would hit experimental warnings on `IngestionDocument.Sections`. Two options:
   - (a) Promote `Documents.Abstractions` to `preview` once #7963 and #7991 land. **Recommended.**
   - (b) Mark the bridged MEDI APIs `[Experimental]`.
4. **New package `Microsoft.Extensions.DataIngestion.DocumentExtraction`** needs a Stage (dev + MEDE0001, matching Extraction), API baseline, README, and inclusion in package scope.
5. **MEVD reference.** Switch DataIngestion from the 9.7.0 package to a ProjectReference on in-repo `VectorData.Abstractions`. The branch needs AutoGenerated keys.
6. **Templates.** The `aichatweb` templates and snapshots must use the new API at merge. #7789 (string keys) must be reconciled with Guid keys.
7. **Correctness bugs that undermine "Grounded":**
   - The MarkdownReader drops content: #7993 / #7994, #7982 / #7983, #7956, #7788. MarkItDown hits the same problem on autolinks (#7672).
   - `MarkItDownMcpReader` returns tool errors as content (#7618).
   - Header and Section chunkers ignore `OverlapTokens` (#7825).
   - `SemanticSimilarityChunker` overflows the embedder context (#7297, in milestone).
   - Chunkers use `AlternativeText ?? Text`, so OCR text is lost when a caption exists. Review comment on #7904.

### Should-have (strongly supports the theme)
- #7465 element metadata → chunks. This is partially addressed by `SourceElements`. Verify the result and close the issue, or add a minimal propagation.
- #7963 traversal completeness and `GetText()`; #7991 well-known roles (`ChatRole`-style struct). The chunkers in #7904 then switch from string literals to roles.
- A Preview 1 → Preview 2 **migration guide** covering the breaking changes.
- Close or retarget the **milestone "Data Ingestion Preview 2"**. #7082 and #7297 are open there; #7825, #7993 and others are missing from it.

### Explicitly out of scope (Preview 3 / "what's next")
- DataRetrieval (#7507 / #7508). It also needs a naming discussion per CZEMacLeod's comment.
- #7992 element identity, relations and locations.
- Element metadata bag, lists and links as first-class concepts (#7988 items 1, 3, 4, 5).
- #7619 MarkItDown URI mode.
- Template issues #6352, #6136 and #6665.

---

## 4. Execution plan (sequenced by dependency)

### Phase A: Spike, then decide (unblocks everything)

Every open decision is settled by a **throwaway but real** C# file-based app (`dotnet run spike.cs`). "Real" means:
- real documents and providers;
- real embeddings, vector stores and failures;
- real consumer code compiled against the actual PR code.

Mocks are used only for fault injection. Each spike:
- answers **one question** and states its **hypothesis and decision rule before it runs**, so the data decides;
- has a scope cap (listed below) instead of an open-ended investigation;
- ends with a `RESULT.md`: an evidence table, a decision, and test cases to carry into the real PR. A summary is posted on the relevant PR or issue, so the DataIngestion maintainers decide from the same evidence.

The current recommendations below are the **hypotheses under test, not conclusions.**

#### S0. Spike harness (prerequisite for S1–S8)
- **Location:** the `spikes/` folder of the `medi-preview2` repo, cloned locally. The spike code is throwaway, but its evidence (`RESULT.md` files, ADRs) is kept.
- **Isolation:** the repo root holds an empty `Directory.Build.props` and an empty `Directory.Build.targets`. These stop file-based apps from importing Directory.Build files from parent folders.
- **Layout:**
  - `corpus/`: a small set of real, redistributable documents:
    - a figure-heavy PDF with captions and text inside the figures (for example an arXiv CC-BY paper);
    - a table-heavy PDF (a public 10-K or government report);
    - a scanned PDF;
    - a DOCX;
    - Markdown from dotnet/docs, including the shapes from #7993, #7982 and #7956;
    - an HTML page.
  - `golden.jsonl`: about 40 Q&A items in the format `{question, docId, page, answerLocation: body|table|figure-ocr|caption}`.
  - `SpikeKit/`: a tiny class library that every spike references with `#:project`. It provides:
    - embedder and chat factories;
    - store factories (InMemory, SQLite-vec, Qdrant, pgvector, Azure AI Search);
    - a golden-set evaluator for recall@k, MRR and cited-page accuracy;
    - `CountingEmbeddingGenerator` and `FaultyChatClient` delegating wrappers;
    - a `RESULT.md` writer.
  - `s1-…/` through `s8-…/`: one folder per spike, with one `.cs` file per variant or scenario.
- **Variants as git worktrees** of the real repo:
  - `wt-sync`: `data-ingestion-preview2` with `main` merged in (produced by S7);
  - `wt-7488`, `wt-7454`, `wt-7904`: each PR head applied onto `wt-sync`;
  - `wt-main`: current `main`.
- **Consumption mode 1:** `#:project <worktree>\src\Libraries\…\*.csproj`.
  - **First task:** a probe file must build against one Arcade-based project. Risks: Arcade SDK resolution through the repo's `global.json`, and the repo's pinned SDK differing from the installed SDK.
- **Consumption mode 2 (fallback):** `dotnet pack` the DataIngestion, Documents and DocumentExtraction projects from each worktree into `feed/<variant>`, with a unique version suffix such as `11.1.0-spike.s1-7488`. Each spike folder gets a `nuget.config` pointing to that feed plus the public package sources. Spikes then use `#:package …@<suffix>`.
- **Shipped packages:** Documents and DocumentExtraction 11.0.1-preview.1 are on NuGet. The CommunityToolkit/AI extraction providers are **not** on NuGet (found in S6); the spikes pack them locally into the spike feed.
- **Machine-specific setup** (PATH, proxies, feed workarounds) lives in a git-ignored `local.md`, never in the repo.
- **Models:**
  - Local by default: Ollama `nomic-embed-text` and `llama3.2`. Results are reproducible and free.
  - One confirmation run per spike on Azure OpenAI (`text-embedding-3-small`, `gpt-4o-mini`).
- **Services needed:** Docker (Qdrant, pgvector), Azure AI Search, Azure Document Intelligence and Content Understanding, and a Mistral key. A spike that lacks a service runs the subset it can and records the gap.
- **Exit:** `probe.cs` prints the assembly version from every worktree.

#### S7. Vehicle dry run: sync and rebase (git spike, runs first, feeds S0)
- **Question:** is "merge `main` into the branch" the cheapest path, or is "rebuild the branch from `main`" cheaper? Rebuilding means cherry-picking the 9 breaking PRs onto a fresh branch cut from `main`.
- **Do:**
  1. Trial-merge in a throwaway worktree.
  2. Record the conflict count and the files involved.
  3. Build `DataIngestion*` and the Documents projects and run their tests.
  4. Apply #7488 and then #7904, recording conflicts and test results again.
  5. Repeat steps 1–4 using the cherry-pick path.
- **Decision rule:** pick the path with fewer manual conflict resolutions in templates, snapshots and `Versions.props`, provided it builds green. The output is the B1 recipe and the `wt-sync` base.

#### S1 → A1. Readerless pipeline shape
- **Hypothesis:** #7488's `Task<IngestionDocument> ProcessAsync(IngestionDocument)` (V1) is enough. Users parallelize themselves, and the `IAsyncEnumerable` shape adds error semantics it can't honor.
- **Variants:**
  - **V0 (no new API):** a custom `IngestionDocumentReader` over rows, on shipped 11.0.1. This tests whether the API is needed at all.
  - **V1:** #7488.
  - **V2:** #7454 / #7453, `IAsyncEnumerable<IngestionResult> ProcessAsync(IAsyncEnumerable<IngestionDocument>)`.
  - **V3:** #7904's overload. It has the same signature as V1. Compare only its semantics: whether it writes to the store, what it returns, and how it emits telemetry.
- **Scenarios** (one file each, run on every variant):
  - `sql.cs`: 500 rows from a real SQLite database (for example a product catalog or a CMS export) → `IngestionDocument` built in code → chunk → embed → SQLite-vec.
  - `extraction.cs`: PdfPig `DocumentExtractionClient` output → pipeline. Is readerless the natural bridge, or is `DocumentExtractionReader`?
  - `faults.cs`:
    - the chat enricher throws on document #3 (a `FaultyChatClient` returning 429);
    - the source iterator throws halfway through (the open problem in #7454);
    - cancellation midway through a run.
    - Record which documents completed, how each error surfaces, whether **partial or orphaned chunks remain in the store**, and the shape of the activity and log tree.
  - `throughput.cs`: 1,000 documents. Compare sequential processing with user `Parallel.ForEachAsync` (V1) against built-in streaming (V2). Measure docs/s, embedding calls and batch fill (`CountingEmbeddingGenerator`), and writer batch counts.
- **Metrics:**
  - user lines of code and new concepts needed;
  - error fidelity;
  - store consistency after failure;
  - throughput;
  - telemetry shape;
  - public API added.
- **Decision rule:**
  - Pick V1, unless V2 is at least **1.5×** faster or **strictly better at store consistency after failure**, with iterator-failure semantics that can be documented in one sentence.
  - If V0 matches V1's ergonomics, consider shipping docs only.
- **Scope cap:** the 4 scenarios × 4 variants above.
- **Output:**
  - a recommendation comment on #7488;
  - close the losing PRs;
  - the exact overload to remove from #7904;
  - store-consistency test cases.

#### S2 → A2. Experimental surface and Documents stage
- **Hypothesis:** with Documents at `Stage=dev`, a typical Preview-1-style MEDI user (Markdown reader + chunker + writer) still hits **EXTEXP0019**. That would make the stage mismatch a real ship blocker.
- **Consumers:** compile each with `#:property TreatWarningsAsErrors=true` to make every diagnostic visible:
  - `classic.cs`: no Documents types written out;
  - `custom-chunker.cs`: iterates `document.Sections` and pattern-matches elements;
  - `custom-reader.cs`: builds elements by hand;
  - `extraction.cs`: `DocumentExtractionReader` + PdfPig, expected to hit EXTEXP0019 and MEDE0001;
  - `var-only.cs`: touches `Sections` only through `var` or `foreach`. Does CS9204 fire on implicit use?
- **Variants:**
  - **Va:** as-is.
  - **Vb:** `Documents.Abstractions` locally flipped to `Stage=preview`.
  - **Vc:** MEDI's bridged members marked `[Experimental("EXTEXP0019")]`.
- **Also measure, per variant:**
  - the ApiChief delta;
  - package validation;
  - what a NuGet consumer sees when the preview package depends on the dev-stage package.
- **Decision rule:**
  - If `classic.cs` shows any diagnostic under Va, then Va can't ship.
  - Pick **Vb** if #7963 and #7991 land and API review signs off; otherwise pick **Vc**.
- **Output:** a diagnostics matrix, posted on #7904, plus the doc wording for any experimental diagnostic that remains.

#### S3 → A3. Image projection (caption vs OCR)
- **Hypothesis:** emitting `caption + "\n\n" + OCR` (P1) recovers figure-only answers without hurting retrieval of body text.
- **Corpus and providers:**
  - Corpus: the figure, scanned and table PDFs from S0.
  - Azure Document Intelligence: OCR and figures.
  - The CommunityToolkit VLM provider: alt text.
  - PdfPig: a no-OCR baseline.
  - `ImageAlternativeTextEnricher` with a vision chat model.
- **Variants:**
  - **P0:** current `AlternativeText ?? Text`;
  - **P1:** caption + OCR;
  - **P2:** `OCR ?? caption`;
  - **P3:** one dedicated chunk per image containing both;
  - **P4:** caption in the chunk, OCR stored in the record only.
- **Metrics:**
  - recall@5 and MRR for each golden bucket (figure-ocr, caption, body);
  - average chunk tokens and the number of chunks over budget;
  - duplicate-text rate, where OCR repeats body text.
- **Decision rule:**
  - Maximize figure-ocr recall, provided body recall drops no more than **2 points**.
  - On a tie, take the simplest variant.
- **Output:** the rule implemented in C2, plus chunker and enricher unit cases built from real samples.

#### S4 → A4. Keys and re-ingestion ("production-ready store")
- **Hypothesis:** Guid auto keys (#7423) work on every store the template offers, and re-ingesting a document replaces its chunks without leaving duplicates.
- **Stores:** InMemory, SQLite-vec, Qdrant, pgvector and Azure AI Search, all through the in-repo MEVD on `wt-sync`.
- **Scenarios:**
  - `idempotent.cs`: ingest the corpus twice with nothing changed. Count records.
  - `update.cs`: edit one document and re-ingest. Do stale chunks remain?
  - `delete.cs`: remove a source document. Is there an API to purge its chunks?
  - `keys.cs`: Guid auto keys vs #7789's string keys on each store, including Azure AI Search.
- **Decision rule:**
  - If any template store fails Guid auto keys, that store gets string keys (rework #7789) or an upstream connector fix.
  - If re-ingesting creates duplicates or leaves stale chunks, deterministic keys or delete-by-document becomes a **Preview 2 blocker**, because the "production-ready store" pillar can't be claimed without it.
- **Output:** a per-store support matrix, the template key decision, and re-ingest guidance for the docs (E3).

#### S5 → A5. Package shape for `DocumentExtractionReader`
- **Variants:**
  - **L1:** a separate package `Microsoft.Extensions.DataIngestion.DocumentExtraction` (as in #7904);
  - **L2:** the reader folded into core `Microsoft.Extensions.DataIngestion`, which then depends on DocumentExtraction.Abstractions;
  - **L3:** the reader lives inside `Microsoft.Extensions.DocumentExtraction`.
- **Measure with throwaway consumers:**
  - transitive package closure, using `dotnet project convert` and then `dotnet package list --include-transitive`;
  - trim and AOT warnings and publish size (file-based apps publish AOT by default);
  - the number of `#:package` lines the hero demo needs;
  - the closure for a Markdown-only user.
- **Decision rule:**
  - Choose L2 if it adds only abstractions-level dependencies and no AOT warnings.
  - Otherwise choose L1, with dev stage, MEDE0001, a baseline and a README.
- **Output:** the package name, stage and diagnostic ID; the release-scope entry; and the README skeleton.

#### S6 → Theme validation. Hero demo end to end ("Grounded")
- **Hypothesis:** the theme's promise holds with real providers today: swap providers with one line, and get page and region citations.
- **Flow:**
  1. A PDF goes through a provider. Swap among PdfPig, Azure Document Intelligence, Content Understanding, Mistral and VLM with one line.
  2. The document is ingested with `DocumentExtractionReader` or readerless, chunked, and written by a `VectorStoreWriter` subclass that overrides `CreateRecord` to persist `docId`, `page` and a polygon JSON.
  3. Vector search retrieves chunks.
  4. Chat answers with `[doc p.N]` citations.
  5. Optionally, a highlighted page crop is rendered as a PNG.
- **Checks:**
  - every provider swap is a single line;
  - per-provider coverage: the share of chunks with at least one page reference, via `SourceElements` → `Sources`;
  - cited-page accuracy on the golden set;
  - whether the hero snippet fits on one screen, for the blog.
  - Binary compatibility: do the CommunityToolkit providers built against shipped Documents 11.0.1 still load against `wt-sync` plus #7963 and #7991?
- **Kill criteria:**
  - If a provider has low coverage, narrow the claim (for example "page citations with providers X and Y") and file CTK issues.
  - If chunking loses the chunk → source mapping, that is a **C2 blocker**.
  - If binary compatibility breaks, CommunityToolkit must re-release in lockstep. That becomes a G4/F3 dependency.
- **Output:** the go/no-go on the exact theme wording, and the seed for the F1 hero sample. This is the one spike whose code is harvested rather than thrown away.

#### S8 → Bug triage. Content-fidelity audit ("nothing silently dropped")
- **Question:** which content-loss bugs actually block the "Grounded" claim?
- **Do:**
  - For each reader (MarkdownReader, MarkItDown file/MCP, and DocumentExtractionReader with each provider), compute **word recall**: the share of source words that appear in the final chunks. Run on shipped 11.0.1, on `wt-sync`, and on `wt-7904`.
  - Inject the shapes from #7993, #7982, #7956, #7788, #7672, #7618, #7825 and #7297.
- **Decision rule:**
  - Any reader below **99%** on the Markdown corpus, or any silent tool error, is a Phase C blocker.
  - Everything else becomes known issues listed in the release notes.
- **Output:** a confirmed blocker list for B2, C3 and C4, plus a before/after fidelity table that the blog can quote.

#### Order and gate
- **Order:**
  1. S7, then S0.
  2. S1, S2 and S5 in parallel. These need only code.
  3. S3, S4, S6 and S8 in parallel. These need models and services.
- **Decision gate:** after the spikes, run one review that walks the `RESULT.md` files and records A1–A5 plus the theme wording in a decision log, appended to this plan. Phases B–G start from the decision log; nothing in them depends on a hypothesis that hasn't been tested.

### Phase B: Unblock the branch
- **B1.** Merge `main` → `data-ingestion-preview2` (one PR, like #7583). Resolve conflicts in templates, `Versions.props` and DI csproj. Switch MEVD to a ProjectReference. CI must be green.
- **B2.** Merge main-targeted MarkdownReader fixes (#7994, #7983, #7788, plus a fix for #7956) **into main first**, then let them flow to the branch with B1 or a follow-up sync. Their tests become the regression bar for #7904's parser rewrite.
- **B3.** Merge #7963 and the #7991 implementation into main (Documents), then sync to the branch.

### Phase C: Land features on the branch
- **C1.** #7488 (readerless pipeline) → branch.
- **C2.** Rebase #7904 onto C1, B2 and B3. Then:
  - Remove the overlapping pipeline overload.
  - Use roles from #7991.
  - Apply the A3 image rule.
  - Keep the B2 regression tests passing.
  - Regenerate API baselines.
- **C3.** Fix #7825 (overlap in `ElementsChunker`; a community fix is in progress) and #7297 (`SemanticSimilarityChunker` pre-splits paragraphs that exceed the embedder budget).
- **C4.** Fix #7618 (MCP `IsError` → throw) and #7672 (MarkItDown autolink).
- **C5.** Verify #7465 with `SourceElements`, and close the issue or add a fix.
- **C6.** Set the Stage per A2 and A5. Run `scripts/MakeApiBaselines.ps1` and the ApiChief delta. Hold an API review for the delta, covering #7904 and #7991.

### Phase D: Merge to main and release
- **D1.** Merge `data-ingestion-preview2` → `main` before the January release branch is staged. Template snapshot tests and AOT/trimming checks must pass.
- **D2.** Update the templates on `main` to show source attribution. Stretch goal: show page citations in the chat UI.
- **D3.** Release via the `release-manager` agent (prepare → publish → validate). The release notes get a dedicated **"Data Ingestion Preview 2"** section with breaking changes and experimental diagnostics (EXTEXP0019 / MEDE0001).
- **D4.** Close the milestone and delete the `data-ingestion-preview2` branch after reconciliation.

### Phase E: Docs (dotnet/docs + repo READMEs)
- **E1.** Package READMEs: DataIngestion, Abstractions, Markdig, MarkItDown, new DataIngestion.DocumentExtraction, and Documents. Use a consistent "any document → cited answer" snippet.
- **E2.** Learn updates:
  - `conceptual/data-ingestion.md`: new architecture diagram with Extraction → Documents → Ingestion → MEVD.
  - `conceptual/medi-library.md`: updated API.
  - `quickstarts/process-data.md` and its snippet: new API.
- **E3.** New Learn articles:
  - "Extract documents with DocumentExtractionClient (swap providers)"
  - "Ingest content from a database or API (readerless pipeline)"
  - "Add citations and source attribution to RAG answers"
  - "Customize vector records and schema"
  - "Migrate from Data Ingestion Preview 1 to Preview 2"
- **E4.** XML docs pass on all new public APIs. Add an `ai-usage` disclosure where applicable.

### Phase F: Samples
- **F1.** **Hero sample "Cited answers"** in dotnet/ai-samples (no MEDI sample exists there yet). It uses Aspire, any CTK provider via configuration, ingestion, and chat with page and region citations.
- **F2.** Update `dotnet-document-extraction-samples` (`05-pipeline.cs`, `06-ingest.cs`) to Preview 2 packages and add `07-cite.cs`.
- **F3.** Make sure the CommunityToolkit/AI providers target the January packages. Add an "ingest" snippet and skill update for each provider.
- **F4.** "Ingest from SQL/CMS" file-based-app sample (`dotnet run app.cs`) for the readerless pipeline (#7082).
- **F5.** Showcase the community video reader (#7927) and the OfficeIMO provider as ecosystem proof points.

### Phase G: Go to market
- **G1.** **.NET Blog post:** "Data Ingestion Preview 2: from any document to a cited answer." Cover the hero demo, the provider swap, readerless ingestion, citations, the breaking-changes summary, and what's next (DataRetrieval).
- **G2.** GitHub release notes section, and pinned issue or discussion "Data Ingestion Preview 2 feedback".
- **G3.** .NET AI Community Standup / On .NET Live demo.
- **G4.** Ecosystem amplification: invite the maintainers of the open-source document providers (for example the CommunityToolkit/AI and OfficeIMO providers) to co-promote. Asks are drafted generically in `content/` and sent by people. Names are attributed publicly only after each party agrees.
- **G5.** Social: short video of the provider swap with citations unchanged.
- **G6.** Signals to watch after release: NuGet downloads per package, issues and API feedback filed, template creation telemetry, provider package adoption.

### Phase H: What's next (Preview 3 teaser, not built now)
- DataRetrieval: the read-side pipeline, reranking and `IRetriever`. This closes the loop: Extraction → Ingestion → Retrieval.
- #7992 identity, relations and frame locations; first-class links, lists and notes (#7988).
- Element-level metadata bag; GA criteria for Documents and DataIngestion.

---

## 5. Ship gates (definition of done)
1. Branch CI green after the main sync. #7904 is merged with API baselines and API review sign-off.
2. Zero open bugs in the "Blockers" list, and the milestone is cleaned up.
3. No unintended experimental warnings for MEDI-only users (A2 resolved).
4. Templates on `main` use the Preview 2 API and template snapshot tests pass.
5. READMEs, Learn articles and the migration guide are merged or ready to publish with the release.
6. Hero sample runs against at least two providers. The blog post is drafted and reviewed.

## 6. Risks
- **API churn while experimental (Documents).** Mitigation: land #7963 and #7991 before promoting the stage. Keep #7992 out.
- **Parser rewrite regressions.** Mitigation: land the MarkdownReader fixes first so their tests guard #7904.
- **Branch merge size.** It is large, 384 commits behind. Mitigation: sync early (B1), and sync again right before D1.
- **Templates and Azure AI Search key type.** Mitigation: decide A4 early.
- **Holiday period before the January cut.** Mitigation: Phases A and B have the highest priority. If C slips, ship Preview 2 without C3 or C4 rather than without #7904.
- **The spikes themselves become the critical path.** Mitigations:
  - S7 and S0 run first, and S1, S2 and S5 need no cloud services.
  - Each spike has a scope cap and a decision rule set before it runs.
  - A missing service shrinks the spike's scope; it never blocks the gate.
- **`#:project` can't build Arcade-based projects from outside the repo.** Mitigation: the S0 probe runs before anything else, and the packed local feed is a ready fallback.
- **S6 disproves part of the theme** (for example, providers don't populate `Sources`). Mitigation: that is the point of S6. Narrow the claim before the blog is written, not after.

---

## 7. Decision log (Stage 1 gate)

Evidence is in `spikes/*/RESULT.md`; each decision is an ADR in `decisions/`. All are **recommended, awaiting owner sign-off** (tracked in issue #13). Public API decisions also need dotnet/extensions API review.

| ID | Recommendation | Evidence |
|---|---|---|
| A1 | dotnet/extensions#7904 pipeline shape (reader constructor kept, readerless `ProcessAsync(IngestionDocument)`), landed separately from its document-model replacement. Defer `IAsyncEnumerable` input. | S1 |
| A2 | Vb (Documents.Abstractions at `preview`) if dotnet/extensions#7963 and #7991 clear API review before code-complete, else Va with the `EXTEXP0019` suppression documented. Skip Vc. | S2 |
| A3 | P1: emit caption + OCR. Figure-OCR recall 60% → 100%, body unchanged. P3 is a Preview 3 candidate. | S3 |
| A4 | Blockers: zero-chunk re-ingest keeps stale chunks, empty Markdown throws, absolute-path `DocumentId`, and the default record fails on Azure AI Search (`DocumentId` not indexed, a regression from #7396; unmapped `Content`/`Embedding` serialized), and documents over 1,000 chunks leave orphans on pgvector (key lookup pages without `ORDER BY`). Should-fix: `VectorStoreWriter.DeleteAsync(documentId)`. Keep Guid keys; land #7789. | S4 (InMemory, SQLite-vec, Qdrant, pgvector, Azure AI Search), S8 |
| A5 | L1: separate DocumentExtraction package at `dev` with MEDE0001. Revisit L2 at `preview`. | S5, S6 |
| T | "Grounded by default." Tagline: "Every chunk knows where it came from: the page, and the region on that page, with providers that report layout." Drop "any document" and "any provider" claims. Document Intelligence gives 100% page and region fidelity out of the box. | S6 (local and cloud) |

**Changes to the plan that follow from the evidence:**
- **Theme (section 1):** the "Any document" pillar becomes "Bring your extractor". "Production-ready store" becomes "Predictable re-ingest and deletes" until the A4 blockers land. The hero uses PdfPig with Docstrum and `SectionChunker`.
- **New Phase C items:**
  - zero-chunk documents purge old chunks and are visible to the caller (S4, S6, S8);
  - empty Markdown yields an empty document (S4, S8);
  - stable default `DocumentId` (S4);
  - order the writer's pre-existing key lookup by key, with a test over 1,000 chunks; without it pgvector leaves 1,000+ orphans per re-ingest once the table is large enough for a parallel scan (S4 finding 8);
  - `VectorStoreWriter.DeleteAsync(documentId)` (S4);
  - `OperationCanceledException` propagation and the `SetMetadata` default (S1);
  - `ImageAlternativeTextEnricher`: one image per call, and surface un-enriched images (S3);
  - `SearchAsync(string)` against an ingestion record throws because the vector input is `AIContent`; fix the DX or document `new TextContent(query)` (S6);
  - `IngestionChunkVectorRecord`: `IsIndexed = true` on `DocumentId` and `[JsonIgnore]` on `Content`/`Embedding`, with a test. Without it Azure AI Search rejects every ingest (S4). Small, separate PR; land early.
- **Citations from `SourceElements`:** use leaf elements only; context sections (Document Intelligence's spans every page) inflate cited pages. Consider splitting content and context sources in API review; region units differ by provider (S6).
- **MarkdownReader:** land dotnet/extensions#7994 *and* #7904's parser fixes; they fix disjoint shapes (S8). The S8 nested-list question ("21 days") is the blog's before/after.
- **Chunkers:** no chunker is page-aware; `HeaderChunker` merges pages. Docs recommend `SectionChunker` for paged documents. `HeaderChunker` ignores `OverlapTokens` (#7825 confirmed).
- **Samples:** guard against empty retrieval; without it the model invents citations (S6).
- **Launch dependency (G4, F3):** publish at least one CommunityToolkit extraction provider (PdfPig) to NuGet. CommunityToolkit follow-ups: Docstrum as the PdfPig default segmenter; page numbers from the VLM provider; pages and paragraph regions from the Content Understanding adapter (today one whole-document element).
- **Verified in the Wave 2 cloud run:** Document Intelligence 100% page and region fidelity; Mistral pages only; Content Understanding adapter coarse (S6). Hosted chat models (`gpt-4.1-mini`, `gpt-4.1`) honor the enricher's one-caption-per-image contract, and the mini caption still drops facts, so A3 P1 stands (S3). #7297 not reproduced with hosted embeddings (S8). pgvector works; Azure AI Search needs the record fix (S4). Local Docker reruns: Qdrant vector search works, and pgvector loses keys when paging a document over 1,000 chunks; `OrderBy(Key)` fixes it (S4 finding 8).
- **Measured the two open PRs live (S9):**
  - dotnet/extensions#7963 lifts app-code reading from 0.05–0.06 to 0.85–0.91 recall on Document Intelligence and Content Understanding (`prebuilt-layout`), and leaves MEDI chunks byte-identical. Position it as the reading API, not a retrieval fix.
  - CommunityToolkit/AI#102 takes VLM answers citing the right page from 0% to 42% (`PageRendering`) and to 100% (with Markdown `ReplyDecoding`).
  - New items:
    - the A3 image-text loss reproduces out of the box on DI and CU charts (12 of 17 tokens);
    - `SectionChunker`/`HeaderChunker` throw at a 256-token budget on table-heavy pages;
    - chunk `SourceElements` cite whole tables (35× the chunk text);
    - the DI adapter crashes on overlapping table cells (CommunityToolkit/AI#95);
    - no Markdown `DocumentExtractionClient` ships for `ReplyDecoding`;
    - rendered VLM mode fails the whole PDF when one page fails;
    - the incomplete-reply guard needs a truthful finish reason;
    - default Content Understanding to `prebuilt-layout` once #7963 and the image fix land.
- **Still unverified:** Cosmos DB and Pinecone (likely hit the same `DocumentId` issue); scanned PDFs; P0 to P4 scoring with a dedicated OCR provider.