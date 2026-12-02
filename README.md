# MEDI Preview 2: "Grounded by default"

A working space for shipping **Microsoft.Extensions.DataIngestion (MEDI) Preview 2** from [dotnet/extensions](https://github.com/dotnet/extensions).

> **From any document to a cited answer.** Use any extractor and any source with one pipeline. Every chunk can be traced back to its source.

This repo holds the plan, the decision records, the spike evidence and the content drafts. **It is not official product documentation or a support channel.** File product bugs and feature requests in [dotnet/extensions](https://github.com/dotnet/extensions/issues).

## Status

| | |
|---|---|
| **Target** | dotnet/extensions monthly release, January 2027. This is a goal, not a commitment. |
| **Current stage** | **1. Evidence**: in progress. S7 done ([result](spikes/s7-vehicle/RESULT.md)): port the MEDI diff onto `main`. |
| **Next checkpoint** | Stage 1: spike evidence feeds decisions A1–A5 and the theme wording |
| **Owner** | Repo owner |

| Stage | Scope | Status |
|---|---|---|
| 0. Home | This repo, issue tracker, sensitivity gate | Done |
| 1. Evidence | Spikes S7, S0, S1–S8 → decision records A1–A5 and theme wording | In progress (S7 done) |
| 2. Engineering | PRs in dotnet/extensions (Phases B–D1) | Not started |
| 3. Content | Docs, samples, blog and release-notes drafts (Phases E–G) | Not started |
| 4. Release | Monthly release (Phase D3–D4) | Not started |

## Decisions

| ID | Question | Status | Record |
|---|---|---|---|
| A1 | Readerless pipeline shape | Proposed, spike S1 | [ADR](decisions/A1-readerless-pipeline-shape.md) |
| A2 | Experimental surface and Documents stage | Proposed, spike S2 | [ADR](decisions/A2-documents-stage.md) |
| A3 | Image caption vs OCR projection | Proposed, spike S3 | [ADR](decisions/A3-image-projection.md) |
| A4 | Keys and re-ingestion | Proposed, spike S4 | [ADR](decisions/A4-keys-and-reingestion.md) |
| A5 | Package shape for `DocumentExtractionReader` | Proposed, spike S5 | [ADR](decisions/A5-extraction-reader-package.md) |
| T | Theme wording | Proposed, spike S6 | [ADR](decisions/T-theme-wording.md) |

## Layout

```
plan.md        full ship plan, Phases A–H (living document)
decisions/     one ADR per decision; git history is the decision log
spikes/        throwaway-but-real C# file-based apps and their RESULT.md evidence
content/       public-facing drafts (blog, release notes, standup, social) until published
scripts/       repo hygiene (sensitivity check)
```

Work is tracked in this repo's [issues](https://github.com/luisquintanilla/medi-preview2/issues), labeled `stage-*` and `phase-*`, with one milestone per stage checkpoint.

## Rules for this public repo

- **No secrets or credentials, ever.** Spikes read keys only from environment variables or `dotnet user-secrets`. Only variable *names* appear in code. Outputs are redacted before they are written.
- **No internal or sensitive information.** That includes internal URLs, feeds, pipelines and release mechanics; machine paths; personal data; private conversations; and unagreed partner plans.
- **No at-mentions** of anyone in files, issues or comments. Refer to roles (owner, maintainers, PR author) instead.
- Run `scripts/check-sensitive.ps1` before every push. A finding blocks the push.

Found something that shouldn't be here? Open an issue without quoting it, or contact the owner directly. Exposed credentials are rotated first, then removed from history.

## License

Code is under the [MIT license](LICENSE).
