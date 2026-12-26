# Mission 30 — Retrieval Metric Contract Hardening

## Objective

Lock down the mathematical and boundary semantics of the test-only retrieval metrics used by Missions 28–29. The goal is to make benchmark interpretation explicit and prevent misleading regression results.

## Metric contract

For a ranked result list and a relevance-judgment dictionary:

- **Precision@K:** number of judged relevant results in the first K positions divided by K. K remains the denominator even when fewer than K results are returned.
- **Recall@K:** judged relevant results in the first K positions divided by all positive-grade items in the supplied judgment set. Relevant items absent from the returned list remain in the denominator.
- **Reciprocal Rank:** reciprocal of the 1-based position of the first positive-grade result within the first K positions; zero when none is found.
- **NDCG@K:** gain uses (2^{grade}-1), discounted by (log_2(rank+1)), and normalized against the ideal ordering of the supplied relevance judgments.
- **Unjudged result IDs:** IDs absent from the judgment dictionary are treated as non-relevant for the measured ranking. They do not add to the relevant denominator or ideal ranking.
- **Empty relevant set:** precision and reciprocal rank are zero; recall and NDCG use the existing neutral value of one. This convention is explicitly tested and must not be mistaken for evidence of retrieval quality.

The judgment dictionary defines the evaluation universe. A benchmark must supply a complete, versioned set of judgments for its intended corpus; a partial judgment set can make recall and NDCG misleading.

## Verification added

Hand-calculated fixtures independently verify:
- unjudged results at the top of the ranking;
- a relevant item missing from the returned list;
- K larger than the number of returned results;
- no relevant item retrieved;
- invalid cutoff and negative relevance grades.

These tests supplement, rather than replace, the synthetic end-to-end and regression benchmarks.

## Boundaries

- Test-only metric contract and synthetic fixtures.
- No runtime retrieval, scoring, ranking, or candidate-selection behavior changes.
- No production thresholds, data persistence, provider configuration, credentials, network, model inference, or OmniRoute changes.
- No user or personal memory data.
- No production activation or real-world quality claim.

## Acceptance

Windows CI must pass repository hygiene/policy checks, Release build, all automated test assemblies, and native executable verification. This mission validates metric semantics over explicit synthetic judgments only. Any real-world evaluation requires a representative, complete, consented judgment set and separate Owner approval.
