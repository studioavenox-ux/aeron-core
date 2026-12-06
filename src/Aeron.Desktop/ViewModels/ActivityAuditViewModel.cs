using System.Collections.ObjectModel;
using Aeron.Contracts;
using Aeron.Core;
using Aeron.Security;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// Activity and Audit Centre — the redacted, hash-chained audit trail.
/// <para>
/// The records shown here are read straight from the durable ledger. They carry only
/// fixed audit kinds, machine detail codes, and opaque correlation prefixes: free text,
/// identity evidence, payloads, and credentials can never appear because the ledger
/// refuses to store them. The screen also reports the integrity state of the chain and
/// the honest protection level of the checkpoint anchor.
/// </para>
/// </summary>
public sealed class ActivityAuditViewModel : ScreenViewModelBase
{
    private const int MaxRecords = 200;

    private readonly SecurityKernelStartupResult _startup;
    private readonly IAeronLogger _logger;

    private string _filterText = string.Empty;
    private string _integrityText = "Unknown";
    private StatusTone _integrityTone = StatusTone.Neutral;
    private string _integrityDetailText = string.Empty;
    private string _lastSequenceText = "0";
    private string _checkpointText = "Unknown";
    private StatusTone _checkpointTone = StatusTone.Warning;
    private string _recordCountText = "0";
    private string _emptyMessage = "No audit records have been written yet.";

    public ActivityAuditViewModel(
        SecurityKernelStartupResult startup,
        IAeronLogger logger)
        : base(
            AeronScreenKey.Activity,
            "Activity and Audit Centre",
            "The durable, append-only, hash-chained audit trail. Read-only and redacted by construction.")
    {
        ArgumentNullException.ThrowIfNull(startup);
        ArgumentNullException.ThrowIfNull(logger);

        _startup = startup;
        _logger = logger;

        Entries = [];
    }

    /// <summary>The audit records currently passing the filter.</summary>
    public ObservableCollection<AuditEntryRowViewModel> Entries { get; }

    /// <summary>Free-text filter over the fixed kind and detail code. Never over payloads.</summary>
    public string FilterText
    {
        get => _filterText;
        set
        {
            if (SetProperty(ref _filterText, value))
            {
                ApplyFilter();
            }
        }
    }

    public string IntegrityText
    {
        get => _integrityText;
        private set => SetProperty(ref _integrityText, value);
    }

    public StatusTone IntegrityTone
    {
        get => _integrityTone;
        private set => SetProperty(ref _integrityTone, value);
    }

    public string IntegrityDetailText
    {
        get => _integrityDetailText;
        private set => SetProperty(ref _integrityDetailText, value);
    }

    public string LastSequenceText
    {
        get => _lastSequenceText;
        private set => SetProperty(ref _lastSequenceText, value);
    }

    public string CheckpointText
    {
        get => _checkpointText;
        private set => SetProperty(ref _checkpointText, value);
    }

    public StatusTone CheckpointTone
    {
        get => _checkpointTone;
        private set => SetProperty(ref _checkpointTone, value);
    }

    public string RecordCountText
    {
        get => _recordCountText;
        private set => SetProperty(ref _recordCountText, value);
    }

    /// <summary>Shown when the filtered result set is empty.</summary>
    public string EmptyMessage
    {
        get => _emptyMessage;
        private set => SetProperty(ref _emptyMessage, value);
    }

    public override Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var kernel = _startup.Kernel;

            if (kernel is null)
            {
                Entries.Clear();
                IntegrityText = "Unavailable";
                IntegrityTone = StatusTone.Error;
                IntegrityDetailText = _startup.Diagnostic;
                CheckpointText = "Unavailable";
                LastSequenceText = "0";
                RecordCountText = "0";
                EmptyMessage = "The security kernel could not be constructed, so no audit trail is available.";
                return Task.CompletedTask;
            }

            var verification = kernel.Audit.VerifyIntegrity();

            IntegrityText = verification.IsHealthy ? "Chain verified" : "Chain unhealthy";
            IntegrityTone = verification.IsHealthy ? StatusTone.Success : StatusTone.Error;
            IntegrityDetailText = verification.IsHealthy
                ? "The hash chain verifies against the protected checkpoint. " + verification.Diagnostic
                : verification.Diagnostic;
            LastSequenceText = verification.LastSequence.ToString(System.Globalization.CultureInfo.InvariantCulture);

            // The checkpoint is a same-user file anchor. AERON says so plainly rather
            // than implying rollback resistance it cannot claim.
            CheckpointText = "Same-user file anchor (weak)";
            CheckpointTone = StatusTone.Warning;

            SetRecords(kernel.ReadAuditTrail(MaxRecords));
            ApplyFilter();
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(ActivityAuditViewModel), "Audit trail refresh failed.", ex);
            Entries.Clear();
            IntegrityText = "Unavailable";
            IntegrityTone = StatusTone.Error;
            IntegrityDetailText = ex.Message;
            EmptyMessage = "The audit trail could not be read: " + ex.Message;
        }

        return Task.CompletedTask;
    }

    private void ApplyFilter()
    {
        var source = _lastRecords;
        var filter = FilterText?.Trim() ?? string.Empty;

        Entries.Clear();

        foreach (var record in source)
        {
            if (filter.Length > 0 &&
                !record.Kind.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                !record.DetailCode.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Entries.Add(new AuditEntryRowViewModel(
                record.Sequence,
                record.RecordedAtUtc,
                record.Kind,
                record.DetailCode,
                record.CorrelationDisplay));
        }

        RecordCountText = Entries.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);

        EmptyMessage = source.Count == 0
            ? "No audit records have been written yet. The ledger starts on the first verified startup."
            : Entries.Count == 0
                ? "No audit record matches the current filter."
                : string.Empty;
    }

    private IReadOnlyList<SecurityAuditEntryView> _lastRecords = [];

    /// <summary>The unfiltered records, kept so filtering does not require a ledger re-read.</summary>
    private void SetRecords(IReadOnlyList<SecurityAuditEntryView> records) => _lastRecords = records;
}
