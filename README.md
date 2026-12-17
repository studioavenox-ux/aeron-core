# AERON

**A native Windows desktop AI assistant, adapted from an existing open-source assistant foundation.**

AERON uses the existing [Spidey007-Arch/JARVIS](https://github.com/Spidey007-Arch/jarvis) codebase as its starting point. It retains the upstream Tauri 2, Rust, React/TypeScript and Python/FastAPI architecture, desktop shell, agent bridge, memory, task, workflow and permission subsystems. This repository is an adaptation of that existing code—not a replacement application written from scratch.

## Current status

The upstream source snapshot has been imported into the AERON migration branch and its source blob hashes were preserved. AERON-specific provider, identity, permission and voice restrictions are being applied. **A Windows build, runtime smoke test and security review have not yet been completed. Do not treat this branch as a release-ready installer.**

## AERON policy

- **AI inference:** AERON exposes only the existing local OmniRoute gateway at `http://127.0.0.1:20128/v1`. The remote model route is selected in the user's existing OmniRoute configuration.
- **No direct paid-provider fallback:** AERON does not expose direct Gemini, OpenAI, Anthropic, OpenRouter, Ollama or arbitrary custom-provider choices.
- **No local LLM inference:** AERON does not download or run language-model weights or local LLM runtimes.
- **Voice:** disabled in this build. Local Whisper/Parakeet/Piper paths and direct Gemini Live calls are not available through the AERON voice API. Voice can return only after a remote-only, no-cost option has been verified.
- **Permissions:** mapped action categories default to Ask; broad Full Control is disabled. Locked high-impact capabilities remain approval-gated.
- **Owner control:** consequential actions must remain under explicit Owner authorization. Permission checks are not delegated to model output.
- **Existing OmniRoute data:** AERON must not install, migrate, overwrite or reset the user's existing OmniRoute configuration or database.

## Architecture

- Desktop shell: Tauri 2 and Rust.
- Interface: React and TypeScript.
- Backend: Python 3.12 and FastAPI.
- Desktop agent: Python Windows integration communicating with the backend over an authenticated local channel.
- Model gateway: the already-configured OmniRoute OpenAI-compatible endpoint.

The upstream MIT licence is retained in [LICENSE](LICENSE). See [UPSTREAM-PROVENANCE.md](UPSTREAM-PROVENANCE.md) for source commit and import details, and [docs/AERON-ADAPTATION-PLAN.md](docs/AERON-ADAPTATION-PLAN.md) for the adaptation boundaries and validation gates.

## Build and validation

The upstream project includes development and packaging instructions in [docs/get-started.md](docs/get-started.md). Those instructions have not yet been fully reconciled with AERON's remote-only and ₹0 requirements. Build and runtime instructions will be published after the AERON Windows pipeline has been validated.

## Licence

AERON is derived from the MIT-licensed upstream project. The upstream copyright and licence notice are retained. AERON-specific changes are modifications of that upstream source; see the provenance record for the exact upstream revision.
