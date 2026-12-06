namespace Aeron.Desktop.ViewModels;

/// <summary>
/// The mutually exclusive presentation states of the Activity and Audit Centre.
/// <para>
/// The screen is in exactly one of these states at any moment. The records list and
/// the state block are both derived from this single value, which is what makes it
/// impossible for the screen to show audit records and an empty-audit message at the
/// same time.
/// </para>
/// </summary>
public enum AuditPresentationState
{
    /// <summary>The durable ledger has not been read yet.</summary>
    Loading = 0,

    /// <summary>
    /// The ledger was read and its chain verified, and at least one record is shown.
    /// </summary>
    Records = 1,

    /// <summary>
    /// The ledger was read and its chain verified, but no record passes the current
    /// filter. This covers both a brand new ledger and a filter that excludes
    /// everything, and the message says which one it is.
    /// </summary>
    Empty = 2,

    /// <summary>
    /// The audit trail could not be read at all: the security kernel was not
    /// constructed, or the ledger could not be opened.
    /// </summary>
    Unavailable = 3,

    /// <summary>
    /// The ledger was readable but its hash chain did not verify. No record can be
    /// presented as trustworthy in that state, so the records are withheld.
    /// </summary>
    IntegrityFailure = 4,
}
