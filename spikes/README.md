# Spikes

Throwaway but real C# file-based apps (`dotnet run app.cs`). Each spike tests one hypothesis from [plan.md](../plan.md), Phase A, and ends with a `RESULT.md` containing its metrics, observations and recommendation. Each RESULT.md feeds one record in `decisions/`.

| Spike | Question | Folder |
|---|---|---|
| S7 | Can Preview 2 ship by merging `main`? (vehicle dry run) | `s7-vehicle/` |
| S0 | Shared harness (SpikeKit): consumption modes, corpus, metrics, redaction | `s0-harness/` |
| S1 | Readerless pipeline shape → A1 | `s1-readerless/` |
| S2 | Experimental surface and stage → A2 | `s2-stage/` |
| S3 | Image caption vs OCR → A3 | `s3-image/` |
| S4 | Keys and re-ingestion → A4 | `s4-keys/` |
| S5 | Package shape → A5 | `s5-package/` |
| S6 | Hero end-to-end (validates the theme) → T | `s6-hero/` |
| S8 | Content-fidelity audit | `s8-fidelity/` |

## Rules

- **Credentials:** read only from environment variables or `dotnet user-secrets`. Code may contain variable *names*, never values. Never commit `.env` files or secrets.
- **Output redaction:** SpikeKit redacts keys, tokens, SAS signatures, bearer headers and resource endpoints before anything is written to the console or to disk. Raw traces stay local and are git-ignored.
- **Least privilege:** use dedicated, short-lived spike resources and delete them after Stage 1.
- **Corpus:** use only files whose license allows redistribution, recorded in [corpus/LICENSES.md](corpus/LICENSES.md). Anything else is fetched locally by `corpus/fetch.ps1` and never committed.
- **Isolation:** the empty `Directory.Build.*` files at the repo root block imports from parent folders.
- **Machine-specific setup** (PATH, proxies, feeds) goes in a git-ignored `local.md`.
