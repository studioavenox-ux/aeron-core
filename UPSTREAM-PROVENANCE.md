# AERON upstream provenance

## Selected foundation

- Project: [Spidey007-Arch/JARVIS](https://github.com/Spidey007-Arch/jarvis)
- Licence: MIT; the upstream `LICENSE` file is retained without modification.
- Upstream branch: `main`
- Imported upstream commit: `c913d098c5418964370ae3ae5d48be015f24f4c2`
- Import timestamp in this work session: 2026-12-17
- Upstream source files: 214
- Aggregate file size reported by the upstream Git tree: 2,842,781 bytes
- AERON migration branch: `aeron/jarvis-foundation-import`
- Initial import commit in the AERON repository: `f27f587302f998a739e214199a462d077c431c4e`

## Integrity method

The upstream Git tree was read at the pinned commit. Each source blob was copied into the AERON repository's Git object database. For each file, the new blob SHA returned by GitHub was compared with the upstream blob SHA. All 214 tree entries were then used to create the imported root tree. The exact upstream Git blob identifiers are therefore preserved in the import commit.

This proves byte identity for the copied Git blobs. It does not prove the upstream author's identity, source-code safety, build reproducibility or runtime correctness.

## AERON adaptation

AERON-specific changes are layered on top of the import commit. They do not alter the upstream repository. Adaptation includes:

- Rebranding the application identity and data directory to AERON.
- Restricting the provider registry to the existing OmniRoute gateway at `http://127.0.0.1:20128/v1`.
- Removing direct provider and local Ollama routes from AERON's provider selection.
- Setting voice and startup speech defaults to disabled and disabling voice API routes.
- Removing local voice/model packages from the AERON Python dependency list.
- Disabling the broad Full Control permission shortcut and setting mapped action categories to Ask by default.
- Adding AERON-specific documentation while retaining the upstream MIT licence notice.

## Upstream attribution

The AERON adaptation is based on [Spidey007-Arch/JARVIS](https://github.com/Spidey007-Arch/jarvis). The upstream MIT licence permits reuse and modification subject to retaining the required copyright and licence notice. The upstream repository remains the source of record for its original authorship and history.
