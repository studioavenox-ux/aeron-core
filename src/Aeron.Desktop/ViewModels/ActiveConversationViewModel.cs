using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Aeron.Contracts;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// Active Conversation — the live conversation surface.
/// <para>
/// AERON has no conversation store and no connected inference provider, so this screen
/// shows an explicit unavailable state and the policy constraints that would govern a
/// real conversation. It never renders a fabricated transcript.
/// </para>
/// <para>
/// The transcript and the empty state are mutually exclusive: the transcript is shown
/// only when there are turns to show, and the empty state only when there are none.
/// The screen can therefore never claim that there is no conversation while it is
/// displaying one.
/// </para>
/// </summary>
public sealed class ActiveConversationViewModel : ScreenViewModelBase
{
    private readonly IAppLifecycle _lifecycle;
    private readonly Func<AiCapabilityStatus> _aiStatus;
    private readonly Func<AeronAppConfig> _config;
    private readonly IAeronLogger _logger;

    private string _stateText = "Unavailable";
    private StatusTone _stateTone = StatusTone.Warning;
    private string _headline = "No active conversation";
    private string _explanation =
        "AERON has no connected inference provider and no conversation store, so there is no live " +
        "conversation to show and no transcript has been recorded.";
    private string _policyVersionText = "Unknown";
    private string _remoteOnlyText = "Unknown";
    private string _localInferenceText = "Unknown";
    private string _paidFallbackText = "Unknown";
    private string _draftText = string.Empty;
    private bool _canSend;
    private string _emptyStateTitle = "No transcript";
    private string _emptyStateMessage =
        "AERON has no connected inference provider and no conversation store. No turn has been received, " +
        "and none has been recorded.";

    public ActiveConversationViewModel(
        IAppLifecycle lifecycle,
        Func<AiCapabilityStatus> aiStatus,
        Func<AeronAppConfig> config,
        IAeronLogger logger)
        : base(
            AeronScreenKey.ActiveConversation,
            "Active Conversation",
            "The live conversation surface. Empty when no conversation exists — never a sample transcript.")
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(aiStatus);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(logger);

        _lifecycle = lifecycle;
        _aiStatus = aiStatus;
        _config = config;
        _logger = logger;

        Transcript = [];
        Constraints = [];

        // The transcript and the empty state are two views of the same fact, so the
        // screen has to be told when the transcript changes.
        Transcript.CollectionChanged += OnTranscriptChanged;
    }

    /// <summary>Transcript turns. Empty whenever there is no live conversation.</summary>
    public ObservableCollection<ConversationTurnViewModel> Transcript { get; }

    /// <summary>The live policy constraints that govern any conversation.</summary>
    public ObservableCollection<CapabilityRowViewModel> Constraints { get; }

    /// <summary>
    /// True when the transcript must be shown. This is true only when there is at
    /// least one turn to show.
    /// </summary>
    public bool ShowsTranscript => Transcript.Count > 0;

    /// <summary>
    /// True when the empty state must be shown. This is always the exact inverse of
    /// <see cref="ShowsTranscript"/>: the two can never be on screen together.
    /// </summary>
    public bool ShowsEmptyState => Transcript.Count == 0;

    /// <summary>The headline of the empty state.</summary>
    public string EmptyStateTitle
    {
        get => _emptyStateTitle;
        private set => SetProperty(ref _emptyStateTitle, value);
    }

    /// <summary>The explanation shown under the empty-state headline.</summary>
    public string EmptyStateMessage
    {
        get => _emptyStateMessage;
        private set => SetProperty(ref _emptyStateMessage, value);
    }

    public string StateText
    {
        get => _stateText;
        private set => SetProperty(ref _stateText, value);
    }

    public StatusTone StateTone
    {
        get => _stateTone;
        private set => SetProperty(ref _stateTone, value);
    }

    public string Headline
    {
        get => _headline;
        private set => SetProperty(ref _headline, value);
    }

    public string Explanation
    {
        get => _explanation;
        private set => SetProperty(ref _explanation, value);
    }

    public string PolicyVersionText
    {
        get => _policyVersionText;
        private set => SetProperty(ref _policyVersionText, value);
    }

    public string RemoteOnlyText
    {
        get => _remoteOnlyText;
        private set => SetProperty(ref _remoteOnlyText, value);
    }

    public string LocalInferenceText
    {
        get => _localInferenceText;
        private set => SetProperty(ref _localInferenceText, value);
    }

    public string PaidFallbackText
    {
        get => _paidFallbackText;
        private set => SetProperty(ref _paidFallbackText, value);
    }

    /// <summary>The draft. It is never transmitted: no provider is connected.</summary>
    public string DraftText
    {
        get => _draftText;
        set => SetProperty(ref _draftText, value);
    }

    /// <summary>True only when a message could actually reach an inference provider.</summary>
    public bool CanSend
    {
        get => _canSend;
        private set => SetProperty(ref _canSend, value);
    }

    public override Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var ai = _aiStatus();
            var config = _config();

            CanSend = ai.IsConnected;
            StateText = ai.IsConnected ? "Connected" : "Unavailable";
            StateTone = ai.IsConnected ? StatusTone.Success : StatusTone.Warning;

            Headline = ai.IsConnected ? "Conversation surface ready" : "No active conversation";
            Explanation = ai.IsConnected
                ? "The provider is connected; the transcript below is the live conversation."
                : "AERON has no connected inference provider and no conversation store, so there is no live " +
                  "conversation to show and no transcript has been recorded.";

            PolicyVersionText = config.SchemaVersion.ToString(System.Globalization.CultureInfo.InvariantCulture);
            RemoteOnlyText = config.Security.RemoteOnlyInference ? "Enforced" : "Violated";
            LocalInferenceText = config.Security.AllowLocalInference ? "Allowed" : "Blocked";
            PaidFallbackText = config.Security.AllowPaidFallback ? "Allowed" : "Blocked";

            Transcript.Clear();

            EmptyStateTitle = ai.IsConnected ? "No turns yet" : "No transcript";
            EmptyStateMessage = ai.IsConnected
                ? "The inference provider is connected, but no turn has been received yet. AERON does not " +
                  "invent one, so the transcript stays empty until the provider sends something."
                : "AERON has no connected inference provider and no conversation store. No turn has been " +
                  "received, and none has been recorded.";

            Constraints.Clear();
            Constraints.Add(new CapabilityRowViewModel(
                "Remote-only inference",
                config.Security.RemoteOnlyInference
                    ? "Enforced. Every inference request must leave the machine; no local model may substitute."
                    : "Policy violation: remote-only inference is not enforced.",
                config.Security.RemoteOnlyInference ? StatusTone.Success : StatusTone.Error,
                isAvailable: config.Security.RemoteOnlyInference));

            Constraints.Add(new CapabilityRowViewModel(
                "Local inference",
                config.Security.AllowLocalInference
                    ? "Allowed by configuration."
                    : "Blocked. No local inference may run on this installation.",
                config.Security.AllowLocalInference ? StatusTone.Warning : StatusTone.Success,
                isAvailable: false));

            Constraints.Add(new CapabilityRowViewModel(
                "Paid fallback provider",
                config.Security.AllowPaidFallback
                    ? "Allowed by configuration."
                    : "Blocked. No paid fallback provider may be substituted.",
                config.Security.AllowPaidFallback ? StatusTone.Warning : StatusTone.Success,
                isAvailable: false));

            Constraints.Add(new CapabilityRowViewModel(
                "Transcript retention",
                "No conversation store exists, so no transcript is persisted, redacted, or replayed.",
                StatusTone.Warning,
                isAvailable: false));

            Constraints.Add(new CapabilityRowViewModel(
                "Runtime",
                $"Core runtime is {_lifecycle.CurrentState}.",
                _lifecycle.CurrentState == AppLifecycleState.Running ? StatusTone.Success : StatusTone.Warning,
                isAvailable: _lifecycle.CurrentState == AppLifecycleState.Running));
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(ActiveConversationViewModel), "Conversation refresh failed.", ex);
            StateText = "Unavailable";
            StateTone = StatusTone.Error;
            Explanation = "The conversation surface could not read live state: " + ex.Message;
            EmptyStateTitle = "Conversation unavailable";
            EmptyStateMessage = "The conversation surface could not read live state: " + ex.Message;
        }

        return Task.CompletedTask;
    }

    private void OnTranscriptChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(ShowsTranscript));
        OnPropertyChanged(nameof(ShowsEmptyState));
    }
}
