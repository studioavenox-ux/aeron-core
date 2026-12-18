# AERON

**AERON is a Windows desktop AI assistant built by adapting an existing open-source desktop agent.**

This repository now uses the existing [Spidey007-Arch/JARVIS](https://github.com/Spidey007-Arch/jarvis) project as its application foundation. This is an adaptation of an existing implementation, not a from-scratch rewrite. The imported upstream revision is `c913d098c5418964370ae3ae5d48be015f24f4c2`; its MIT licence and original copyright notice remain in [LICENSE](LICENSE).

## Foundation

- Desktop shell: Tauri 2 / Rust
- Interface: React / TypeScript
- Agent backend: Python 3.12 / FastAPI
- The source includes chat, memory, agent workflows, scheduling, browser and desktop integration, connectors and approval controls. Imported features are not yet certified as AERON-ready.

## AERON constraints

- **Remote inference only.** AERON connects to the existing OmniRoute gateway at `http://127.0.0.1:20128/v1`. The local endpoint is a bridge; model inference must remain remote.
- **No local model runtime or weights.** Local Ollama and other local inference providers are excluded. Do not download model weights or install local inference runtimes for AERON.
- **No gateway management.** AERON only checks whether the existing OmniRoute endpoint responds. It must not install, start, stop, reconfigure, or modify OmniRoute or its data.
- **No direct paid-provider integration.** Requests go through the single configured gateway. AERON does not collect direct provider keys or add paid-provider fallbacks. The selected upstream route's cost depends on OmniRoute configuration and must be checked before use; a model name alone does not prove that inference is free.
- **Approval-first control.** Mapped desktop, file, system, connector and other consequential actions must default to Ask or Block. Full-control bypass is disabled. High-risk actions remain approval-gated.
- **Voice is off by default.** Local ASR/TTS and speech-model downloads are excluded from this migration baseline. Voice requires separate verification of a remote no-cost path before enablement.
- **Data isolation.** AERON stores its runtime data under `%LOCALAPPDATA%\AERON-Desktop`, separate from the upstream JARVIS folder. This migration does not import or overwrite existing JARVIS or OmniRoute user data.

## Development

Requirements inherited from upstream include Windows 10/11, Node.js, Rust/Tauri tooling and Python 3.12. See the upstream [getting-started guide](https://github.com/Spidey007-Arch/jarvis/blob/main/docs/index.md) and review scripts before running them.

Do not run local-model setup scripts. Do not use the upstream Ollama setup path. Do not start or alter OmniRoute as part of AERON validation.

## Status

This is the `arena/aeron-tauri-migration` branch. The upstream source import is complete; AERON identity and policy adaptation are in progress. No successful Windows build, device-level verification or complete security audit is claimed yet.
