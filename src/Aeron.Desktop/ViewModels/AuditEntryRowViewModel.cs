using System.Globalization;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// One row in the audit centre. The fields are exactly what the durable ledger
/// exposes: sequence, timestamp, fixed kind, machine detail code, and an opaque
/// correlation prefix. No payload, no identity evidence, no free text.
/// </summary>
public sealed class AuditEntryRowViewModel : ObservableObject
{
    public AuditEntryRowViewModel(
        long sequence,
        DateTimeOffset recordedAtUtc,
        string kind,
        string detailCode,
        string correlationDisplay)
    {
        Sequence = sequence;
        RecordedAtUtc = recordedAtUtc;
        Kind = kind;
        DetailCode = detailCode;
        CorrelationDisplay = correlationDisplay;
    }

    public long Sequence { get; }

    public DateTimeOffset RecordedAtUtc { get; }

    public string Kind { get; }

    public string DetailCode { get; }

    public string CorrelationDisplay { get; }

    /// <summary>The recorded timestamp formatted for the ledger's UTC convention.</summary>
    public string RecordedAtDisplay =>
        RecordedAtUtc.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC";
}
