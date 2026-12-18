using System.Collections.ObjectModel;
using System.Globalization;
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
/// <para>
/// The screen is in exactly one <see cref="AuditPresentationState"/> at a time. Both the
/// records list and the state block are driven from that single value, so the screen can
/// never show audit records and an empty-audit message at the same time.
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
    private string _stateMessage = "The durable ledger is being read from disk.";
    private AuditPresentationState _presentationState = AuditPresentationState.Loading;

    /// <summary>True once the ledger has been read and its chain verified.</summary>
    private bool _ledgerReadable;

    /// <summary>The unfiltered records, kept so filtering does not require a ledger re-read.</summary>
    private IReadOnlyList<SecurityAuditEntryView> _lastRecords = [];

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

    /// <summary>
    /// The single presentation state of the screen. Everything visible on the screen
    /// is derived from it, so the states can never be mixed.
    /// </summary>
    public AuditPresentationState PresentationState
    {
        get => _presentationState;
        private set
        {
            if (SetProperty(ref _presentationState, value))
            {
                OnPropertyChanged(nameof(ShowsRecords));
                OnPropertyChanged(nameof(ShowsStateMessage));
                OnPropertyChanged(nameof(IsLoadingState));
                OnPropertyChanged(nameof(IsEmptyState));
                OnPropertyChanged(nameof(IsUnavailableState));
                OnPropertyChanged(nameof(IsIntegrityFailureState));
                OnPropertyChanged(nameof(StateTitle));
                OnPropertyChanged(nameof(StateTone));
            }
        }
    }

    /// <summary>True when the records list must be shown.</summary>
    public bool ShowsRecords => _presentationState == AuditPresentationState.Records;

    /// <summary>
    /// True when the state block must be shown. This is always the exact inverse of
    /// <see cref="ShowsRecords"/>: the records list and the state block are mutually
    /// exclusive by construction.
    /// </summary>
    public bool ShowsStateMessage => _presentationState != AuditPresentationState.Records;

    /// <summary>True while the ledger is still being read.</summary>
    public bool IsLoadingState => _presentationState == AuditPresentationState.Loading;

    /// <summary>True when the ledger holds no record that passes the current filter.</summary>
    public bool IsEmptyState => _presentationState == AuditPresentationState.Empty;

    /// <summary>True when the audit trail could not be read at all.</summary>
    public bool IsUnavailableState => _presentationState == AuditPresentationState.Unavailable;

    /// <summary>True when the audit chain failed its integrity verification.</summary>
    public bool IsIntegrityFailureState => _presentationState == AuditPresentationState.IntegrityFailure;

    /// <summary>The headline of the state block.</summary>
    public string StateTitle => _presentationState switch
    {
        AuditPresentationState.Records => "Audit records",
        AuditPresentationState.Empty => "No matching audit records",
        AuditPresentationState.Unavailable => "Audit trail unavailable",
        AuditPresentationState.IntegrityFailure => "Chain integrity failed",
        _ => "Reading the audit trail",
    };

    /// <summary>The semantic tone of the state block.</summary>
    public StatusTone StateTone => _presentationState switch
    {
        AuditPresentationState.Records => StatusTone.Success,
        AuditPresentationState.Empty => StatusTone.Neutral,
        AuditPresentationState.Unavailable => StatusTone.Error,
        AuditPresentationState.IntegrityFailure => StatusTone.Error,
        _ => StatusTone.Neutral,
    };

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

    /// <summary>The explanation shown under the state headline.</summary>
    public string StateMessage
    {
        get => _stateMessage;
        private set => SetProperty(ref _stateMessage, value);
    }

    public override Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var kernel = _startup.Kernel;

            if (kernel is null)
            {
                EnterUnavailable(
                    "The security kernel could not be constructed, so no audit trail is available.",
                    _startup.Diagnostic);
                return Task.CompletedTask;
            }

            var verification = kernel.Audit.VerifyIntegrity();

            IntegrityText = verification.IsHealthy ? "Chain verified" : "Chain unhealthy";
            IntegrityTone = verification.IsHealthy ? StatusTone.Success : StatusTone.Error;
            IntegrityDetailText = verification.IsHealthy
                ? "The hash chain verifies against the protected checkpoint. " + verification.Diagnostic
                : verification.Diagnostic;
            LastSequenceText = verification.LastSequence.ToString(CultureInfo.InvariantCulture);

            // The checkpoint is a same-user file anchor. AERON says so plainly rather
            // than implying rollback resistance it cannot claim.
            CheckpointText = "Same-user file anchor (weak)";
            CheckpointTone = StatusTone.Warning;

            SetRecords(kernel.ReadAuditTrail(MaxRecords));

            if (!verification.IsHealthy)
            {
                // A chain that does not verify cannot be presented as a healthy record
                // list. The records are withheld and the failure is stated plainly,
                // because a redacted but unverifiable trail is worse than no trail.
                _ledgerReadable = false;
                Entries.Clear();
                RecordCountText = "0";
                EmptyMessage = string.Empty;
                TransitionTo(
                    AuditPresentationState.IntegrityFailure,
                    "The audit chain did not verify, so no record can be presented as trustworthy. " +
                    verification.Diagnostic);
                return Task.CompletedTask;
            }

            _ledgerReadable = true;
            ApplyFilter();
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(ActivityAuditViewModel), "Audit trail refresh failed.", ex);
            EnterUnavailable("The audit trail could not be read: " + ex.Message, ex.Message);
        }

        return Task.CompletedTask;
    }

    private void EnterUnavailable(string message, string detail)
    {
        _ledgerReadable = false;
        SetRecords([]);
        Entries.Clear();
        RecordCountText = "0";
        LastSequenceText = "0";
        IntegrityText = "Unavailable";
        IntegrityTone = StatusTone.Error;
        IntegrityDetailText = detail;
        CheckpointText = "Unavailable";
        CheckpointTone = StatusTone.Error;
        EmptyMessage = message;
        TransitionTo(AuditPresentationState.Unavailable, message);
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

        RecordCountText = Entries.Count.ToString(CultureInfo.InvariantCulture);

        if (!_ledgerReadable)
        {
            // The ledger itself is unreadable or unverified. A filter can never promote
            // the screen into the records state, because there is nothing trustworthy
            // to promote it to.
            return;
        }

        if (Entries.Count > 0)
        {
            EmptyMessage = string.Empty;
            TransitionTo(AuditPresentationState.Records, string.Empty);
            return;
        }

        EmptyMessage = source.Count == 0
            ? "No audit records have been written yet. The ledger starts on the first verified startup."
            : "No audit record matches the current filter.";

        TransitionTo(AuditPresentationState.Empty, EmptyMessage);
    }

    private void TransitionTo(AuditPresentationState state, string message)
    {
        StateMessage = message;
        PresentationState = state;
    }

    /// <summary>The unfiltered records, kept so filtering does not require a ledger re-read.</summary>
    private void SetRecords(IReadOnlyList<SecurityAuditEntryView> records) => _lastRecords = records;
}
