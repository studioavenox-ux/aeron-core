using System.Collections.ObjectModel;
using Aeron.Contracts;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// Assistant Workspace — the primary destination of the AERON shell.
/// <para>
/// Every value on this screen is read from a live service. AERON has no inference
/// provider connected and no conversation store, so the screen reports an explicit
/// empty state and a disabled composer instead of fabricating a conversation.
/// </para>
/// </summary>
public sealed class AssistantWorkspaceViewModel : ScreenViewModelBase
{
    private readonly IAppLifecycle _lifecycle;
    private readonly Func<MemoryRuntimeStatus> _memoryStatus;
    private readonly Func<AiCapabilityStatus> _aiStatus;
    private readonly Func<SecurityStatusSnapshot> _securityStatus;
    private readonly Action<AeronScreenKey> _navigate;
    private readonly IAeronLogger _logger;

    private string _greeting = string.Empty;
    private string _runtimeText = "Unknown";
    private StatusTone _runtimeTone = StatusTone.Neutral;
    private string _aiText = "Offline";
    private StatusTone _aiTone = StatusTone.Warning;
    private string _ownerText = "Unknown";
    private StatusTone _ownerTone = StatusTone.Neutral;
    private string _memoryText = "Unknown";
    private StatusTone _memoryTone = StatusTone.Neutral;
    private string _agentSummary = "0 registered agents";
    private string _providerText = AiCapabilityStatus.NotConfiguredText;
    private string _modelText = AiCapabilityStatus.NotConfiguredText;
    private string _conversationEmptyMessage =
        "No conversations exist. AERON has no inference provider connected and no conversation store, " +
        "so nothing has been received and nothing has been written.";
    private string _composerDisabledReason =
        "Sending is unavailable: no inference provider is registered, so a message could not be answered.";
    private string _composerText = string.Empty;

    public AssistantWorkspaceViewModel(
        IAppLifecycle lifecycle,
        Func<MemoryRuntimeStatus> memoryStatus,
        Func<AiCapabilityStatus> aiStatus,
        Func<SecurityStatusSnapshot> securityStatus,
        Action<AeronScreenKey> navigate,
        IAeronLogger logger)
        : base(
            AeronScreenKey.AssistantWorkspace,
            "Assistant Workspace",
            "Your AERON command centre. Live capabilities only — nothing here is simulated.")
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(memoryStatus);
        ArgumentNullException.ThrowIfNull(aiStatus);
        ArgumentNullException.ThrowIfNull(securityStatus);
        ArgumentNullException.ThrowIfNull(navigate);
        ArgumentNullException.ThrowIfNull(logger);

        _lifecycle = lifecycle;
        _memoryStatus = memoryStatus;
        _aiStatus = aiStatus;
        _securityStatus = securityStatus;
        _navigate = navigate;
        _logger = logger;

        Capabilities = [];
        Conversations = [];
        QuickActions = [];

        // Navigation is exposed as a command so the view can bind to it without
        // reaching for the shell's view model.
        NavigateCommand = new RelayCommand(parameter =>
        {
            if (parameter is AeronScreenKey key)
            {
                _navigate(key);
            }
        });
    }

    /// <summary>Navigates to another AERON screen. Parameter is an <see cref="AeronScreenKey"/>.</summary>
    public RelayCommand NavigateCommand { get; }

    /// <summary>Live capability rows, each backed by a verifiable repository fact.</summary>
    public ObservableCollection<CapabilityRowViewModel> Capabilities { get; }

    /// <summary>Conversation list. Empty whenever no conversation exists.</summary>
    public ObservableCollection<ConversationRowViewModel> Conversations { get; }

    /// <summary>Navigation shortcuts offered on the workspace.</summary>
    public ObservableCollection<QuickActionViewModel> QuickActions { get; }

    public string Greeting
    {
        get => _greeting;
        private set => SetProperty(ref _greeting, value);
    }

    public string RuntimeText
    {
        get => _runtimeText;
        private set => SetProperty(ref _runtimeText, value);
    }

    public StatusTone RuntimeTone
    {
        get => _runtimeTone;
        private set => SetProperty(ref _runtimeTone, value);
    }

    public string AiText
    {
        get => _aiText;
        private set => SetProperty(ref _aiText, value);
    }

    public StatusTone AiTone
    {
        get => _aiTone;
        private set => SetProperty(ref _aiTone, value);
    }

    public string OwnerText
    {
        get => _ownerText;
        private set => SetProperty(ref _ownerText, value);
    }

    public StatusTone OwnerTone
    {
        get => _ownerTone;
        private set => SetProperty(ref _ownerTone, value);
    }

    public string MemoryText
    {
        get => _memoryText;
        private set => SetProperty(ref _memoryText, value);
    }

    public StatusTone MemoryTone
    {
        get => _memoryTone;
        private set => SetProperty(ref _memoryTone, value);
    }

    public string AgentSummary
    {
        get => _agentSummary;
        private set => SetProperty(ref _agentSummary, value);
    }

    public string ProviderText
    {
        get => _providerText;
        private set => SetProperty(ref _providerText, value);
    }

    public string ModelText
    {
        get => _modelText;
        private set => SetProperty(ref _modelText, value);
    }

    /// <summary>Explains why the conversation list is empty.</summary>
    public string ConversationEmptyMessage
    {
        get => _conversationEmptyMessage;
        private set => SetProperty(ref _conversationEmptyMessage, value);
    }

    /// <summary>Explains why the composer cannot send.</summary>
    public string ComposerDisabledReason
    {
        get => _composerDisabledReason;
        private set => SetProperty(ref _composerDisabledReason, value);
    }

    /// <summary>The draft text. It is never transmitted anywhere.</summary>
    public string ComposerText
    {
        get => _composerText;
        set => SetProperty(ref _composerText, value);
    }

    /// <summary>
    /// A message can only be sent when an inference provider is actually connected.
    /// It never is in this build, so the composer stays disabled.
    /// </summary>
    public bool CanSendMessage => _aiStatus().IsConnected;

    public override Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var lifecycleState = _lifecycle.CurrentState;
            RuntimeText = lifecycleState.ToString();
            RuntimeTone = lifecycleState switch
            {
                AppLifecycleState.Running => StatusTone.Success,
                AppLifecycleState.Faulted => StatusTone.Error,
                AppLifecycleState.Stopping or AppLifecycleState.Stopped => StatusTone.Warning,
                _ => StatusTone.Neutral
            };

            Greeting = lifecycleState == AppLifecycleState.Running
                ? "AERON is running. Here is the live state of your workspace."
                : $"AERON is {lifecycleState}. Live capabilities are shown below.";

            var ai = _aiStatus();
            AiText = ai.ConnectionText;
            AiTone = ai.IsConnected ? StatusTone.Success : StatusTone.Warning;
            ProviderText = ai.ProviderText;
            ModelText = ai.ModelText;
            ComposerDisabledReason = ai.IsConnected
                ? string.Empty
                : "Sending is unavailable: " + ai.Detail;

            var memory = _memoryStatus();
            MemoryText = memory.State;
            MemoryTone = memory.State switch
            {
                "Running" => StatusTone.Success,
                "Faulted" => StatusTone.Error,
                "Disabled" => StatusTone.Warning,
                _ => StatusTone.Neutral
            };

            var security = _securityStatus();
            OwnerText = security.OwnerSessionActive
                ? "Owner authenticated"
                : security.OwnerEnrolled
                    ? "Owner enrolled · no active session"
                    : "No Owner enrolled";
            OwnerTone = security.OwnerSessionActive
                ? StatusTone.Success
                : StatusTone.Warning;

            AgentSummary =
                $"{security.RegisteredAgentCount.ToString(System.Globalization.CultureInfo.InvariantCulture)} registered agents · " +
                $"{security.RevokedAgentCount.ToString(System.Globalization.CultureInfo.InvariantCulture)} revoked";

            // Conversations are only ever added from a live conversation store. AERON has
            // none, so the list stays empty and the empty message explains why.
            Conversations.Clear();
            ConversationEmptyMessage =
                "No conversations exist. AERON has no inference provider connected and no conversation " +
                "store, so nothing has been received and nothing has been written.";

            RefreshCapabilities(security);
            RefreshQuickActions();
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(AssistantWorkspaceViewModel), "Assistant workspace refresh failed.", ex);
            RuntimeText = "Unavailable";
            RuntimeTone = StatusTone.Error;
            ConversationEmptyMessage = "The workspace could not read live state: " + ex.Message;
        }

        return Task.CompletedTask;
    }

    private void RefreshCapabilities(SecurityStatusSnapshot security)
    {
        Capabilities.Clear();

        Capabilities.Add(new CapabilityRowViewModel(
            "Inference",
            _aiStatus().Detail,
            StatusTone.Warning,
            isAvailable: false));

        Capabilities.Add(new CapabilityRowViewModel(
            "Conversation history",
            "No conversation store exists in this build, so no history is kept or displayed.",
            StatusTone.Warning,
            isAvailable: false));

        Capabilities.Add(new CapabilityRowViewModel(
            "Voice",
            "No audio capture, wake-word, or speech-synthesis capability is registered in this build.",
            StatusTone.Warning,
            isAvailable: false));

        var memory = _memoryStatus();
        Capabilities.Add(new CapabilityRowViewModel(
            "Memory",
            memory.Detail,
            memory.State switch
            {
                "Running" => StatusTone.Success,
                "Faulted" => StatusTone.Error,
                "Disabled" => StatusTone.Warning,
                _ => StatusTone.Neutral
            },
            isAvailable: memory.State == "Running"));

        Capabilities.Add(new CapabilityRowViewModel(
            "Security kernel",
            security.AuditStatus == SecuritySubsystemStatus.Healthy
                ? $"Audit chain verified · {security.AuditLastSequence.ToString(System.Globalization.CultureInfo.InvariantCulture)} anchored records"
                : $"Audit chain unhealthy: {security.AuditDiagnostic}",
            security.AuditStatus == SecuritySubsystemStatus.Healthy ? StatusTone.Success : StatusTone.Error,
            isAvailable: security.AuditStatus == SecuritySubsystemStatus.Healthy));

        Capabilities.Add(new CapabilityRowViewModel(
            "Local memory persistence",
            "Persistent production memory is disabled by policy and stays disabled until the Owner approves " +
            "the data-protection decision. Nothing is written to disk.",
            StatusTone.Warning,
            isAvailable: false));
    }

    private void RefreshQuickActions()
    {
        QuickActions.Clear();
        QuickActions.Add(new QuickActionViewModel(
            "Open Active Conversation",
            "Review the live conversation surface and the policy that governs it.",
            AeronScreenKey.ActiveConversation,
            _navigate));
        QuickActions.Add(new QuickActionViewModel(
            "Open Voice Interface",
            "Review the voice surface and its availability in this build.",
            AeronScreenKey.VoiceInterface,
            _navigate));
        QuickActions.Add(new QuickActionViewModel(
            "Open Security Dashboard",
            "Owner authority, approvals, the audit chain, and the emergency stop.",
            AeronScreenKey.Security,
            _navigate));
        QuickActions.Add(new QuickActionViewModel(
            "Open Activity and Audit Centre",
            "Read the redacted, hash-chained audit trail.",
            AeronScreenKey.Activity,
            _navigate));
    }
}
