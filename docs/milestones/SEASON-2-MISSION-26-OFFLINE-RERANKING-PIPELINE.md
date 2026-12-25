# AERON — Season 2, Mission 26: Offline Reranking Pipeline Contract

**Branch:** `arena/mission-26-offline-reranking-pipeline`  
**Parent:** Mission 25 — Gate-Preserving Reranking Selection  
**Status:** Opt-in in-process orchestration contract; not wired into production retrieval.

## Objective

Provide one testable orchestration seam that composes the existing relevance-gated candidate set and bounded reranking executor without changing AERON's current deterministic retrieval path.

## Implemented

- `RerankingPipeline.ExecuteAsync<T>` creates a local candidate set from scored retrieval items.
- Only `RelevanceDecision.Allow` candidates are eligible; `AllowSilent` and `Block` never reach the reranker.
- Invalid candidate identity/content disables the attempt and preserves the original allowed items.
- Empty eligible sets short-circuit without invoking a reranker.
- The existing executor enforces the timeout and validates complete score mappings.
- The pipeline maps returned IDs back to original `ScoredCandidate<T>` objects; provider output cannot replace source text or relevance decisions.
- Disabled, invalid, timeout, and failure paths retain deterministic local order.
- Caller cancellation propagates.

## Tests

Synthetic-only tests cover filtering, original-object preservation, empty-set short-circuit, invalid candidate fallback, invalid response fallback, disabled mode, and cancellation.

## Explicit boundaries

- No modification to `MemoryRetriever`, `MemoryService`, or dependency injection.
- No provider implementation, HTTP client, external transmission, credentials, provider/model selection, or paid service.
- No local inference, model downloads, persistence changes, or OmniRoute access.
- No production activation. A separate Owner-authorized milestone is required before connecting this seam to actual retrieval or any external provider.
