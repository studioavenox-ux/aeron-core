# Mission 28 — Retrieval Quality Evaluation and Regression Benchmarks

## Objective

Establish a deterministic, provider-independent evaluation baseline for AERON's opt-in reranking pipeline using synthetic query/candidate fixtures.

## Evaluation metrics

The test-only metric helper calculates:
- Precision@K
- Recall@K
- Mean Reciprocal Rank (per-query reciprocal rank, averaged by the benchmark)
- Normalized Discounted Cumulative Gain (NDCG@K)

The corpus has three fixed synthetic queries with graded relevance labels. Each query is evaluated before and after the real in-process RerankingPipeline executes against a deterministic fake reranker.

## Regression gates

- Per-query NDCG@3 must not regress.
- Per-query reciprocal rank must not regress.
- Corpus-average NDCG@3 and MRR must improve on this deliberately constructed synthetic fixture.
- Perfect ranking, duplicate IDs, and an empty relevant set have explicit metric tests.
- Metrics are test-only; no production thresholds or scoring weights are changed.

## Boundaries

- Synthetic text and identifiers only.
- Fake reranker only; no provider, credentials, network, or model inference.
- The actual opt-in pipeline is exercised, but no production service or dependency injection registration is modified.
- No persistent memory is read or written.
- No real user data is collected.
- No production activation, provider selection, or OmniRoute change.

## Acceptance

Windows CI must pass repository hygiene/policy checks, Release build, all automated test assemblies, and native executable verification. Passing these checks validates the test harness, not production retrieval quality. Any production activation requires a separate Owner-approved milestone and a representative, consented evaluation dataset.
