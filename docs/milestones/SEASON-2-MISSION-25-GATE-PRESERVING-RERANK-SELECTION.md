# AERON — Season 2, Mission 25: Gate-Preserving Reranking Selection

**Branch:** `arena/mission-25-gate-preserving-rerank-selection`  
**Parent:** Mission 24 — Bounded Reranking Execution Guard  
**Status:** Offline selection contract only. No provider, network transport, registration, persistence, or production activation.

## Objective

Create a narrow seam between AERON's existing relevance gate and the optional reranking executor. The seam must expose only candidates already marked `Allow`, preserve the locally held source objects, and make reranker output ordering-only.

## Implemented contract

- `RerankingCandidateSet<T>` accepts the existing `ScoredCandidate<T>` sequence.
- Only `RelevanceDecision.Allow` candidates are eligible. `AllowSilent` and `Block` are never exposed.
- Candidate identity and text are extracted from local source objects. Blank content or duplicate IDs disables reranking for the set.
- At most 50 candidates are submitted, preserving the existing deterministic order for the capped selection.
- Applying an order requires an exact permutation of the submitted IDs. Unknown, duplicate, missing, or extra IDs fall back to the original allowed order.
- The returned values are the original `ScoredCandidate<T>` objects, not provider-returned text or metadata.
- Candidates beyond the 50-item cap remain in their original order after the reranked subset.

## Explicit non-goals

- No change to `MemoryRetriever` production behavior.
- No live provider adapter, HTTP client, API key, or provider registration.
- No use of hosted inference or external disclosure.
- No local inference, model downloads, or paid fallback.
- No change to memory persistence or OmniRoute.
- No production enablement. The helper remains an unreferenced, testable contract until a separately approved integration milestone.

## Verification

Synthetic tests cover gate filtering, original-object/content preservation, invalid permutation fallback, duplicate identity, empty eligible sets, the 50-candidate cap, and invalid content. CI remains the authoritative build/test result for this branch.
