# AERON adaptation and validation plan

## Goal

Adapt the existing MIT-licensed JARVIS desktop-assistant codebase into AERON. Preserve its working architecture and useful subsystems; make policy changes in place. Do not create a replacement app or reconstruct existing functionality from scratch.

## Baseline kept

- Tauri 2 / Rust desktop shell and process supervisor.
- React / TypeScript interface and desktop panels.
- Python / FastAPI backend.
- Authenticated local backend-to-agent bridge.
- Existing memory, conversations, task tracking, workflows, browser, document and desktop-control subsystems.
- Existing permission and approval framework, subject to AERON's stricter defaults.
- Upstream tests and MIT licence notice.

## AERON-specific constraints

### Model routing

Only the existing OmniRoute gateway is exposed to AERON:
`http://127.0.0.1:20128/v1`

The gateway must already be configured by the Owner with an allowed free remote route. AERON must not silently choose a paid provider, use a direct-provider fallback, or download local model weights. AERON must not install or modify OmniRoute or its database/configuration.

### Voice and local inference

Voice remains disabled. The inherited source contains local Whisper/Parakeet/Piper code and a direct Gemini Live implementation; those paths are not authorised for AERON v1. Voice API routes are disabled, voice and startup-briefing defaults are false, and local speech packages are removed from the application requirements. Re-enable voice only after a genuinely remote-only, no-cost path and its data handling have been reviewed and tested.

### Permissions and authority

- Full Control is unavailable.
- Mapped consequential capabilities default to Ask.
- High-impact capabilities remain locked to explicit approval.
- Model output and external content cannot grant authority.
- Any action that changes files, settings, credentials, accounts, external services or security posture remains subject to Owner approval.
- Do not treat ordinary conversational consent as blanket permission for future autonomous actions.

### Persistence and security gates

This port does not itself authorize new credential storage, key creation, database migrations, backup activation, cross-device sync, live dispatch, broad automation, or changes to the AERON threat model. Existing unresolved M2 Owner decisions remain gates. Do not infer answers from the JARVIS implementation.

## Validation gates

1. **Source/import:** verify the pinned upstream commit, retained MIT notice, file-tree completeness and branch ancestry.
2. **Static:** verify provider allowlist, endpoint pinning, voice API denial, no local inference dependencies, disabled Full Control and AERON identity/data paths.
3. **Build:** run TypeScript checks, Python tests and the Windows Tauri packaging workflow.
4. **Runtime:** verify first launch, backend/agent supervision, model listing and chat via the existing OmniRoute endpoint, memory, task stop/approval behaviour, and clean shutdown.
5. **Security:** review command/file/browser/MCP/connector boundaries, prompt-injection handling, secrets handling, data retention, backups and Owner approval flows.
6. **Release:** only after the above pass, prepare an installer and release notes. Do not merge an unvalidated migration branch into `main`.

## Known non-claims

The upstream project is not being treated as production-certified. A source import or passing unit test does not establish secure OS isolation, complete prompt-injection resistance, correct remote provider pricing, or a successful runtime on the Owner's Windows device. Those require separate evidence.
