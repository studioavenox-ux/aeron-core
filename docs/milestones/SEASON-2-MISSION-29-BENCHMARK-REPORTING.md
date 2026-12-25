# Mission 29 — Benchmark Reporting and Reproducibility

## Objective

Produce a deterministic, machine-readable report from the synthetic retrieval benchmark measurements established in Mission 28.

## Report contract

The test-only report contains:
- schema version and fixture version;
- SHA-256 fingerprint of a canonical fixture description;
- explicit `SyntheticOnly` marker;
- evaluation cutoff K and metric definitions;
- per-query baseline and reranked metric snapshots in ordinal query-ID order;
- corpus-average Precision@K, Recall@K, reciprocal rank (MRR when averaged), and NDCG@K.

Serialization uses a fixed record/property order and stable query ordering. The same fixture description and measurements therefore produce byte-identical JSON. The fixture fingerprint changes when the canonical fixture description changes.

## Validation

- Identical inputs serialize identically, independent of comparison input order.
- Aggregate metrics reconcile with the per-query values.
- Fixture fingerprint changes when the canonical fixture description changes.
- Duplicate query IDs are rejected.
- The serialized artifact identifies its schema and synthetic-only scope.

## Boundaries

- Reporting helper and tests live only in the test assembly.
- No benchmark report is persisted or uploaded by application runtime.
- No wall-clock performance claims or flaky timing thresholds.
- No real user data, personal memory, credentials, provider SDK, network, or model inference.
- No production retrieval behavior, scoring weights, dependency injection, provider configuration, or OmniRoute changes.
- No production activation.

## Acceptance

Windows CI must pass repository hygiene/policy checks, Release build, all automated test assemblies, and native executable verification. This validates deterministic reporting over the synthetic fixture only; it does not establish real-world retrieval quality. Production activation remains a separate Owner-approved milestone requiring representative, consented evaluation data.
