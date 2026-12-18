# AERON — JARVIS-derived desktop migration (experimental)

> **Architecture boundary:** The canonical AERON application remains the existing proprietary WPF/.NET 10 solution in [`Aeron.sln`](Aeron.sln). This Tauri 2 / React / Python shell is an experimental, parallel adaptation of JARVIS for review. It does not replace or delete the original AERON application, and it is not an accepted architecture change.

This experimental shell reuses the existing [Spidey007-Arch/JARVIS](https://github.com/Spidey007-Arch/jarvis) implementation; it is not a from-scratch rewrite. The imported upstream revision is `c913d098c5418964370ae3ae5d48be015f24f4c2`. Its MIT licence is preserved separately at [`third_party/JARVIS/LICENSE`](third_party/JARVIS/LICENSE), and its original documentation is kept under [`upstream-docs/jarvis/`](upstream-docs/jarvis/).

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

## Run AERON from source

This is currently a **source-run development build**, not a packaged installer. The inherited JARVIS documentation under `upstream-docs/jarvis/docs/` is reference material only; some pages describe upstream voice, provider, and local-model features that AERON has deliberately disabled.

Requirements: Windows 10/11, Python 3.12, Node.js, and Rust/Tauri tooling.

From the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\setup\install-deps.ps1
npx tauri dev
```

The setup script installs only the dependencies in `requirements.txt` and the frontend packages. It does not install a local AI runtime or download model weights.

Before starting AERON, configure the existing OmniRoute instance yourself with a **remote** model route. AERON checks only `http://127.0.0.1:20128/v1`; it does not start or manage OmniRoute. In first-run setup, select the existing gateway and choose **CHECK GATEWAY**.

Do not run upstream local-model or voice setup instructions. Do not add direct AI-provider keys to AERON. The route's actual cost depends on your OmniRoute configuration and must be checked there.

There is **no installer yet**. Release packaging for the Python backend and agent sidecars is not complete, so do not treat a Release bundle as ready to install. Device-level testing on the target Windows PC and a full security review also remain outstanding.

## Status

The original AERON WPF/.NET 10 solution and its governance/security records remain intact in the repository. This parallel JARVIS-derived Tauri shell is experimental, source-run only, and pending Owner review. The migration branch is `arena/aeron-tauri-migration`.
