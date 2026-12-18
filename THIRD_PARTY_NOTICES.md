# Third-Party Notices — AERON

> Copyright (c) 2026 Avenox Studio. All Rights Reserved.

This file records third-party projects and packages that AERON references, has audited, or has incorporated. It is maintained alongside the adoption audit in [`docs/foundation/`](docs/foundation/SIR-THADDEUS-ADOPTION-AUDIT.md).

## 1. Upstream project: Sir Thaddeus (incorporated in part: memory store)

- **Project:** Sir Thaddeus
- **Repository:** https://github.com/raydeStar/sir-thaddeus
- **Audited revision:** `845b50c9b450d77cf7d634dd90bc72bee37844b5`
- **Licence:** Apache License, Version 2.0 (upstream `LICENSE`, verified via the GitHub licence API)
- **Copyright:** The upstream `LICENSE` does not name a copyright holder. Attribution is to the upstream project and its owner, `raydeStar`, and its contributors.
- **NOTICE file:** none exists upstream.
- **Current use in AERON:** Phase 1 memory store, copied and adapted into `src/Aeron.Infrastructure/Memory/` (domain model, retrieval rules, SQLite/FTS5 store and schema), from upstream `packages/memory/SirThaddeus.Memory` and `packages/memory-sqlite/SirThaddeus.Memory.Sqlite` at `845b50c`. Each ported file carries an attribution header. The embedding and LLM-client path was removed. The upstream `LICENSE` is bundled at `src/Aeron.Infrastructure/Memory/LICENSE-SIR-THADDEUS-APACHE-2.0.txt`. Excluded from this port: `AutoMemoryExtractor` (stores without consent), all model downloads, and all LLM and embedding clients. Recorded in `docs/foundation/MIGRATION-MAP.md`.
- **Document ingestion (Phase 1):** the RTF control-word stripping in `src/Aeron.Infrastructure/Memory/Documents/DocumentIngestion.cs` is adapted from upstream `packages/document-reader/SirThaddeus.DocumentReader/RtfDocumentReader.cs` at `845b50c`, modified to operate on bytes rather than file paths. The attribution header is in the file. Plain-text, Markdown and CSV ingestion is AERON code and uses no upstream code. The upstream PDF and Office readers are **not** incorporated (deferred pending parser-safety and licence review). No new NuGet package was added for ingestion.
- **Trademark:** Apache-2.0 §6 grants no trademark rights. "Sir Thaddeus" is not AERON's product name.

## 2. Dependencies assessed by the audit

Licences were confirmed from GitHub repository metadata unless marked otherwise.

| Package | Licence | Status in AERON |
|---|---|---|
| Microsoft.Data.Sqlite | MIT | **In use** (AERON `Aeron.Infrastructure`, pinned in `Directory.Packages.props`) |
| Photino.NET | Apache-2.0 | Not used (excluded: browser-wrapper shell) |
| KokoroSharp.CPU | MIT | Not used (excluded: local model download) |
| Microsoft.Playwright (.NET) | MIT | Not used (excluded for now) |
| ModelContextProtocol (C# SDK) | Licence transitioning MIT → Apache-2.0; **pinned version not verified** | Not used (deferred to M7; verify first) |
| PdfPig | Apache-2.0 | Not used (deferred to M5) |
| DocumentFormat.OpenXml | MIT | Not used (deferred to M5) |
| Serilog | Apache-2.0 | Not used |
| AngleSharp | MIT | Not used (deferred) |
| HtmlAgilityPack | MIT | Not used (deferred) |
| YamlDotNet | MIT | Not used (excluded) |
| NCalc | MIT | Not used (deferred) |
| Cronos | MIT | Not used (deferred to M7) |
| NUlid | MIT | Not used |
| SQLitePCLRaw | Apache-2.0 | Not referenced directly. It may appear transitively through `Microsoft.Data.Sqlite`; the exact transitive set is **not verified** here (no NuGet restore is possible in the audit environment). |
| SmartReader | **Not verified** | Not used. Verify before any use. |
| SearXNG (bundled upstream in `apps/searxng`) | **AGPL-3.0-or-later** | **Excluded.** Not to be bundled or linked. |
| Kokoro / Piper / Whisper.cpp model weights | Model-specific | **Excluded.** Local model weights are forbidden (C-04). |

## 3. Attribution obligations

- Apache-2.0 requires that any redistribution of upstream source includes a copy of the licence and preserves copyright, patent, trademark and attribution notices. The licence copy is bundled with the ported memory code (see section 1).
- Any modified file ported from upstream must carry a prominent notice stating that it was changed.

## 4. Maintenance

This file is updated in the same pull request that adds, removes, or changes a third-party dependency or ported component.

## 3. JARVIS desktop shell (experimental migration)

- **Project:** JARVIS desktop assistant
- **Repository:** https://github.com/Spidey007-Arch/jarvis
- **Imported revision:** `c913d098c5418964370ae3ae5d48be015f24f4c2`
- **Licence:** MIT
- **Copyright:** Copyright (c) 2026 Spidey007-Arch
- **Current use:** An experimental, parallel Tauri 2 / React / Python desktop shell and agent/backend adaptation for AERON review. The imported upstream source remains distinguishable from the original AERON WPF/.NET 10 solution. The upstream licence text is preserved at `third_party/JARVIS/LICENSE`; upstream documentation is preserved under `upstream-docs/jarvis/`.
- **Scope:** This notice applies to the JARVIS-derived files only. It does not replace, relicense, or supersede the repository-root proprietary AERON notice in `LICENSE`.
