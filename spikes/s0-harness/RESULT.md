# S0 result: shared spike harness

**Status:** done. **Feeds:** none (infrastructure). **Issue:** medi-preview2#5.

## What exists

| Piece | Path | Purpose |
|---|---|---|
| Variant packer | `s0-harness/pack.ps1` | Packs the MEDI closure (10 projects) from a dotnet/extensions checkout as `11.1.0-spike.<variant>` into the git-ignored `spikes/feed/`. |
| Runner | `run.ps1` | `./run.ps1 <spike.cs> -Variant v0\|port\|v7488\|v7454\|v7904`. Passes `-p:Medi=<version>` and `-p:Variant=<v>`, and sets `SPIKE_VARIANT`. |
| Feeds | `nuget.config` | `spike-feed` + nuget.org + the public dotnet11 feed. `local/nuget.config` (git-ignored) overrides it per machine. |
| SpikeKit | `SpikeKit/` | Models (OpenAI-compatible endpoint, Ollama by default), store factory (InMemory, SQLite), wrappers (`ContentEmbedder`, `CountingEmbeddingGenerator`, `HashEmbedder`, `FaultyChatClient`), Markdown report with redaction. |
| Corpus | `corpus/` | 6 synthetic Markdown docs about a fictional ferry operator, one generated image, 12 golden questions. All CC0, written for this repo. |
| Probe | `probe.cs` | Exit check: prints the compile-time variant and the resolved `IngestionPipeline` shape. |

## Variants

| Variant | Source | Version |
|---|---|---|
| v0 | Published Preview 1 | `11.0.1-preview.1.26570.2` |
| port | Preview 2 branch ported onto current `main` (S7) | `11.1.0-spike.port` |
| v7488 | port + dotnet/extensions#7488 | `11.1.0-spike.v7488` |
| v7454 | port + dotnet/extensions#7454 | `11.1.0-spike.v7454` |
| v7904 | port + dotnet/extensions#7904 | `11.1.0-spike.v7904` |

## Probe output (exit check)

| Variant | Constructors | `ProcessAsync` overloads |
|---|---|---|
| v0 | `IngestionPipeline<T>(reader, IngestionChunker<T>, IngestionChunkWriter<T>, options, loggerFactory)` | `(DirectoryInfo, string, SearchOption)`, `(IEnumerable<FileInfo>)` → `IAsyncEnumerable<IngestionResult>` |
| port | `(reader, chunker, writer, options, loggerFactory)` | same two as v0 |
| v7488 | `(chunker, writer, options, loggerFactory)` | `Task<IngestionDocument> (IngestionDocument)`; `(reader, DirectoryInfo, …)`; `(reader, IEnumerable<FileInfo>)` |
| v7454 | `(chunker, writer, options, loggerFactory)` | `IAsyncEnumerable<IngestionResult> (IAsyncEnumerable<IngestionDocument>)`; `(reader, DirectoryInfo, …)`; `(reader, IEnumerable<FileInfo>)` |
| v7904 | `(reader, chunker, writer, options, loggerFactory)` **and** `(chunker, writer, options, loggerFactory)` | `Task<IngestionDocument> (IngestionDocument)`; same two as port |

## Findings

1. **MSBuild properties work in file-based app directives** (SDK 11.0.100): `#:package Microsoft.Extensions.DataIngestion@$(Medi)` and `#:property DefineConstants=$(DefineConstants);VARIANT_$(Variant.ToUpperInvariant())` both resolve. One spike file serves every variant, with `#if VARIANT_*` for API differences.
2. **Preview 1 → Preview 2 is already a source break for every user:** `IngestionPipeline<T>`, `IngestionChunker<T>` and `IngestionChunkWriter<T>` became non-generic. Release notes and the migration section must lead with this (Phase F).
3. **#7488 and #7454 add a second break on top:** the reader moves from the constructor to each file/directory call. #7904 is additive over the port (readerless constructor plus `ProcessAsync(IngestionDocument)`). Input to A1 (medi-preview2#14).
4. **Packs built from `main` need the public dotnet11 feed** for .NET 11 runtime packages (`11.0.0-rc.3.*`). This applies only to spikes; shipped packages resolve from nuget.org.
5. **`Microsoft.Extensions.DataIngestion.DocumentExtraction` exists only in v7904.** Spikes that need it must use that variant.

## How to reproduce

```powershell
# in a dotnet/extensions checkout with the variant branch checked out and its SDK on PATH
./spikes/s0-harness/pack.ps1 -Repo <checkout> -Variant port
# from spikes/
./run.ps1 probe.cs -Variant port
```