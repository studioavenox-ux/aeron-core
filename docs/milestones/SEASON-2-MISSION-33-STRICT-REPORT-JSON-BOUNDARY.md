# Mission 33 — Strict Benchmark Report JSON Boundary

## Objective

Harden the test-only synthetic benchmark report import boundary so that JSON ambiguity, oversized documents, unknown fields, and excessive nesting cannot bypass the independent report validator.

## Implemented

- Add a 256 KiB UTF-8 document-size limit before parsing.
- Require a JSON object as the document root.
- Reject duplicate property names recursively in objects and arrays.
- Disallow comments, trailing commas, unknown properties, and case-insensitive property-name matching.
- Cap JSON nesting depth at 16.
- Deserialize only after structural checks, then run the Mission 32 integrity validator.
- Add tests for valid round-trip input, duplicate keys, unknown fields, invalid root, oversized input, excessive depth, malformed JSON, and semantic validation after decoding.

## Scope and safety

The codec remains inside the test assembly and is not used by production runtime code. Fixtures are synthetic. No runtime retrieval, persistence, telemetry, provider configuration, credentials, network transport, model inference, local model runtime, model weights, or OmniRoute changes.

## Validation

Windows CI is required. This PR is draft-only and must not be merged without explicit Owner approval.
