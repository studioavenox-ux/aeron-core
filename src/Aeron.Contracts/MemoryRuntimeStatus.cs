namespace Aeron.Contracts;

/// <summary>
/// Truthful runtime description of AERON's memory service.
/// <para>
/// The desktop shell cannot reference the infrastructure assembly directly, so the
/// composition root projects the memory subsystem onto this contract. Every field
/// reflects the live service state; nothing here is a placeholder.
/// </para>
/// </summary>
/// <param name="Mode">The configured storage mode, e.g. "Disabled" or "EphemeralInMemory".</param>
/// <param name="State">The live service state, e.g. "Disabled", "Running", "Faulted".</param>
/// <param name="Detail">A short operator-facing explanation of the current state.</param>
/// <param name="IsPersistentStorageEnabled">
/// True only when the service writes user data to durable storage. AERON's production
/// persistent memory stays disabled until the Owner approves the data-protection policy,
/// so this is false in every shipped configuration.
/// </param>
public sealed record MemoryRuntimeStatus(
    string Mode,
    string State,
    string Detail,
    bool IsPersistentStorageEnabled);
