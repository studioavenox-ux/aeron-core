# AERON — Season 2, Mission 22: Nemotron Retrieval Integration

**Branch:** `arena/mission-22-nemotron-retrieval-design`  
**Parent:** Mission 21 — Storage Owner Decision Pack  
**Owner direction:** NVIDIA `nvidia/Nemotron-3.5-Rerank-1B-BF16` is the preferred reranking candidate for AERON's document/memory retrieval pipeline, subject to validation and provider eligibility.  
**Status:** Architecture and integration gate only. No NVIDIA account, API key, live request, model download, local runtime, or persistent storage is authorized by this mission.

## 1. Model role — do not treat the reranker as a chat model

`Nemotron-3.5-Rerank-1B` is a cross-encoder reranking model. Given a text query and candidate document passages (text, image, or both), it produces one relevance logit per candidate. A higher logit means a more relevant candidate; it is not a probability, confidence percentage, or generated answer.

It is **not** AERON's conversational/generation model and must never be registered as `GeneralChat`, `Coding`, or `ToolCalling`.

Proposed retrieval flow:

1. Existing deterministic retrieval selects a bounded candidate set (BM25/lexical retrieval initially).
2. AERON applies its existing sensitivity and relevance gates.
3. The reranker orders only candidates that already passed those gates.
4. AERON applies deduplication, per-source caps, and citation collection.
5. A separate, independently eligible chat model receives the selected passages and generates the answer.

The reranker may improve ordering. It may **not** authorize a sensitive item, remove a safety restriction, create a citation, or convert an irrelevant item into an allowed result.

## 2. Fit with the current AERON implementation

The current `MemoryRetriever` explicitly uses deterministic BM25/rule scoring and sets `queryEmbedding` to null because AERON does not run local models. It retrieves candidates from `IMemoryStore`, applies `RelevanceGate`, and then ranks, deduplicates, caps and assembles a `MemoryPack`.

The first integration should preserve this baseline and insert reranking only as an optional, fail-closed ordering stage. If no eligible reranker is configured, times out, returns malformed scores, omits candidate IDs, or fails validation, the existing deterministic ranking remains authoritative. No retry may bypass provider rate limits.

A dense-embedding stage is not a prerequisite for a first BM25-to-rerank experiment. NVIDIA's companion `Nemotron-3.5-Embed-1B` is a possible later retrieval stage; it produces embeddings and is a different model with a separate endpoint, quota and eligibility review. Do not silently add it to the approved model set.

## 3. Model and service facts to verify at implementation time

- Model ID: `nvidia/Nemotron-3.5-Rerank-1B-BF16`.
- Model family: multimodal text/document-image reranker; published text evaluation covers 34 languages and image retrieval evaluation covers 18 languages.
- Model output: relevance logits, one per input candidate.
- Document input may include text, page images, or both. For AERON's first implementation, use text chunks only because the current document ingestion pipeline is text-format oriented.
- Maximum source-model sequence length: 32,768 tokens across text and image tokens.
- NVIDIA's API reference allows 1–512 passages per request. The initial AERON experiment should be capped at 50 candidates to match the model's documented top-50 reranking evaluation setup; this is a conservative application choice, not an API limit.
- Hosted endpoint documented by NVIDIA: `POST https://ai.api.nvidia.com/v1/retrieval/nvidia/nemotron-3.5-rerank-1b/reranking`.
- Download terms: OpenMDW License Agreement 1.1 (OpenMDW-1.1). Do not describe this checkpoint as Apache-2.0; the model card lists Apache-2.0 only for named base-model components.
- NVIDIA's catalogue currently labels the hosted endpoint "Free Endpoint". This label is not a guaranteed quota, a 1B-token entitlement, a service-level agreement, or proof of account eligibility.

Official references:
- Model card: https://build.nvidia.com/nvidia/nemotron-3_5-rerank-1b/modelcard
- API reference: https://build.nvidia.com/nvidia/nemotron-3_5-rerank-1b/apireference
- Hosted model page: https://build.nvidia.com/nvidia/nemotron-3_5-rerank-1b
- Download checkpoint: https://huggingface.co/nvidia/Nemotron-3.5-Rerank-1B-BF16
- License: https://openmdw.ai/license/
- NVIDIA API Trial Terms: https://assets.ngc.nvidia.com/products/api-catalog/legal/NVIDIA%20API%20Trial%20Terms%20of%20Service.pdf

## 4. Mandatory blockers before any hosted request

### 4.1 Account-holder age and acceptance

The NVIDIA API Trial Terms state that the agreement can be accepted only by an adult of legal age in the country where the service is used. AERON must not accept the terms, create an account, obtain a key, or operate the hosted endpoint under a minor's authority. This is a hard eligibility gate, not a technical workaround. A parent or guardian must review the current terms and determine whether they permit this family project's use before any adult-controlled service is considered.

### 4.2 Privacy and data disclosure

The NVIDIA API Catalog trial experience states that inputs and outputs may be recorded to provide the trial and improve NVIDIA products, and warns against submitting confidential information or personal data unless expressly permitted.

AERON's memory and document chunks may contain personal or confidential information. Therefore:
- No personal memories, personal documents, secrets, credentials, prompts, completions, or private source content may be sent to the hosted trial endpoint.
- No real-content request may occur until the project's G2 disclosure/privacy policy is resolved, adult account eligibility is established, and a separate Owner authorization explicitly approves the exact data classes and disclosure.
- Initial integration tests must use synthetic, non-personal fixtures only and an in-process fake transport. No real NVIDIA endpoint is called during this mission.

### 4.3 Existing AERON provider gates

Mission 20's provider eligibility scheduler remains fail-closed. A catalogue label of `Free Endpoint` is not enough. The provider profile must have current official terms, permitted proxy/relay usage, verified adult account eligibility, region eligibility, and confirmed zero-cost status. Unknown, guardian-required, or stale states remain excluded.

The existing pre-M3 decisions for the exact OmniRoute `CLIENT_API` endpoint, provider/model allowlist, credential custody, and G2 disclosure remain unresolved. Mission 22 does not resolve them.

## 5. Runtime and device constraints

- AERON remains remote-inference only. Do not download model weights, install Transformers/vLLM/CUDA/NIM, or enable local inference on APEX.
- NVIDIA's published source-runtime compatibility lists NVIDIA Ampere, Hopper and Blackwell GPUs on Linux. APEX's Intel integrated graphics / Windows environment is not a listed supported deployment target.
- The hosted endpoint is not enabled by this mission. A separate adult/Owner eligibility and disclosure approval is required before even a synthetic hosted smoke test.
- No paid endpoint or paid fallback is allowed under the current ₹0 constraint.

## 6. Data, accounting and persistence boundaries

- Production persistence remains `Disabled` under the Owner-confirmed OD-8(a) hold.
- The current process-local usage ledger remains process-local. Do not add a SQLite table, telemetry file, new database, or backup to count reranker usage.
- Keep usage categories separate: `generation`, `embedding`, and `reranking`. Report reranker input work separately from user-facing generated-answer tokens; do not inflate the 1B/month generation objective with retrieval work.
- Count only provider-reported token usage. If the endpoint does not provide auditable token usage or its request-level accounting semantics, record usage as unknown and do not add estimates to verified totals.
- The hosted endpoint's available quota, resets, throttles, and token accounting must be confirmed from official current evidence. "Free Endpoint" alone is not a monthly quota.

## 7. Required implementation design

When blockers are resolved in a separately authorized milestone:

1. Introduce a narrow reranking abstraction that accepts a query and immutable candidate IDs/text and returns the same IDs with finite scores.
2. Keep the provider adapter in the infrastructure boundary; no HTTP client, API key, or provider-specific SDK belongs in `Aeron.Core` or the memory domain.
3. Preserve the current deterministic ranking as the no-provider fallback.
4. Validate exact one-to-one response mapping, candidate identity, finite scores, duplicate/missing/extra IDs, request-size limits, cancellation and timeout.
5. Apply the sensitivity/relevance gate **before** reranking and re-check the candidate ID set after the provider response.
6. Never trust provider-returned text as source content. Return original locally held candidate content and original source references only.
7. Do not log request bodies, document text, query text, credentials, or model outputs. Diagnostics may contain only bounded structural status and correlation IDs.
8. Add tests using synthetic fixtures for ordering, empty results, duplicate IDs, missing IDs, invalid scores, timeout, cancellation, provider errors, deterministic fallback, and preservation of existing gates/citations.
9. Perform a use-case benchmark against the existing BM25 baseline before enabling the reranker by default.

## 8. Acceptance criteria

- AERON builds and all existing tests pass without changing storage-mode behavior.
- Reranker is an optional ranking stage only and cannot change sensitivity/relevance decisions.
- Provider unavailable or unapproved means deterministic local ranking continues; no request is sent.
- Synthetic tests prove correct ID-to-score association and fail-closed behavior for malformed responses.
- No credentials, real providers, personal content, local model weights, or persistent usage writes are introduced.
- The feature remains disabled in production until all account, terms, privacy, quota, data-disclosure and Owner authorization gates are explicitly satisfied.

## 9. Mission 22 status

**Selected design target:** NVIDIA Nemotron 3.5 Rerank 1B for document reranking, subject to technical evaluation and compliance gates.

**Not approved or implemented:** hosted API use, local model execution, account/key setup, real provider registration, personal-data disclosure, embedding service, persistent vector store, durable token ledger, or production activation.

**Current safe state:** existing BM25/rule-based retrieval remains active; no reranking call is made; production persistence remains Disabled; OmniRoute remains untouched.
