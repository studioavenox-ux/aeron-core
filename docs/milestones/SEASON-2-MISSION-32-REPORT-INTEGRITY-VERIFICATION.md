# Mission 32 — Benchmark Report Integrity & Independent Verification

## Objective

Add an independent, test-only validator for the synthetic retrieval benchmark report contract established in Missions 28–31.

## Implemented

- Verify the supported schema version and require a non-empty fixture version.
- Require the explicit `SyntheticOnly` boundary.
- Validate positive K and exact metric-definition labels for that K.
- Validate SHA-256 fingerprint shape and recompute it from the supplied canonical fixture description.
- Require non-empty, unique, ordinal-sorted query IDs.
- Validate all per-query and aggregate metric values as finite and within [0, 1].
- Independently recompute baseline and reranked corpus averages and reject aggregate drift.
- Exercise valid JSON round-trip and tampering scenarios for schema, synthetic marker, fingerprint, K/definitions, query ordering/identity, metric values, missing values, and aggregate values.

## Scope and safety

This is confined to the test assembly and synthetic fixtures. The validator is not registered or called by production runtime code. No production retrieval, ranking, scoring, persistence, telemetry, provider configuration, credentials, network transport, model inference, local model runtime, model weights, or OmniRoute changes.

## Validation

Windows CI is required. This PR is draft-only and must not be merged without explicit Owner approval.
