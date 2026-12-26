# Mission 31 — Benchmark Input and Numerical Safety

## Objective

Harden the test-only retrieval benchmark against adversarial numeric inputs and malformed metric snapshots without changing runtime retrieval behavior.

## Changes

- NDCG gain calculations use a mathematically equivalent normalized gain scale. Dividing every gain by the maximum possible gain leaves the NDCG ratio unchanged while avoiding direct exponentiation of untrusted integer relevance grades.
- Benchmark report creation rejects null comparison entries and metric snapshots containing NaN, positive/negative infinity, or values outside the inclusive [0, 1] interval.
- Adversarial tests cover maximum integer relevance grades, finite/bounded NDCG output, perfect ordering at extreme grades, invalid numeric snapshots, and null comparison entries.

## Numerical contract

For a non-empty judgment set, each gain is normalized relative to the largest grade in that set before discounted summation. The common scale cancels between DCG and ideal DCG. An all-zero judgment set retains the existing neutral NDCG convention. Metric report snapshots must be finite and lie in [0, 1].

## Boundaries

- Test-assembly-only evaluation and report helpers.
- No production ranking, retrieval, scoring, or candidate-selection changes.
- No user memory, real user data, persistence, provider configuration, credentials, network, model inference, or OmniRoute changes.
- No production activation and no real-world retrieval-quality claim.

## Acceptance

Windows CI must pass repository hygiene/policy checks, Release build, all automated test assemblies, and native executable verification. Results validate numerical safety for synthetic benchmark inputs only.
