using System.Collections.ObjectModel;
using Aeron.Contracts;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// Voice Interface — the voice surface.
/// <para>
/// AERON has no audio capture, wake-word, or speech-synthesis capability in this build
/// and the project has no dependency that could provide one. The screen therefore
/// renders an explicit unavailable state: the microphone control stays disabled, the
/// level meter stays flat, and the reason is stated. Voice is never faked.
/// </para>
/// </summary>
public sealed class VoiceInterfaceViewModel : ScreenViewModelBase
{
    private readonly IAppLifecycle _lifecycle;
    private readonly Func<AiCapabilityStatus> _aiStatus;
    private readonly IAeronLogger _logger;

    private bool _isAvailable;
    private string _stateText = "Unavailable";
    private StatusTone _stateTone = StatusTone.Warning;
    private string _headline = "Voice is unavailable";
    private string _explanation =
        "AERON has no audio capture, wake-word, or speech-synthesis capability registered in this build. " +
        "The surface below is shown so the capability and its absence are explicit.";
    private double _inputLevel;
    private string _transcriptStatusText = "No transcript";
    private string _providerText = AiCapabilityStatus.NotConfiguredText;

    public VoiceInterfaceViewModel(
        IAppLifecycle lifecycle,
        Func<AiCapabilityStatus> aiStatus,
        IAeronLogger logger)
        : base(
            AeronScreenKey.VoiceInterface,
            "Voice Interface",
            "Push-to-talk, wake word, and synthesis. Shown as unavailable when the capability is absent.")
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(aiStatus);
        ArgumentNullException.ThrowIfNull(logger);

        _lifecycle = lifecycle;
        _aiStatus = aiStatus;
        _logger = logger;

        Components = [];
    }

    /// <summary>The individual voice components and their real availability.</summary>
    public ObservableCollection<CapabilityRowViewModel> Components { get; }

    /// <summary>
    /// True only when capture, wake-word, and synthesis are all genuinely present.
    /// </summary>
    public bool IsAvailable
    {
        get => _isAvailable;
        private set => SetProperty(ref _isAvailable, value);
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

    /// <summary>
    /// The live input level. It stays at zero because no capture device is opened;
    /// a moving meter would be a fabrication.
    /// </summary>
    public double InputLevel
    {
        get => _inputLevel;
        private set => SetProperty(ref _inputLevel, value);
    }

    public string TranscriptStatusText
    {
        get => _transcriptStatusText;
        private set => SetProperty(ref _transcriptStatusText, value);
    }

    public string ProviderText
    {
        get => _providerText;
        private set => SetProperty(ref _providerText, value);
    }

    public override Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // No voice capability is registered anywhere in this build. The screen reports
            // that fact rather than implying a microphone is listening.
            IsAvailable = false;
            StateText = "Unavailable";
            StateTone = StatusTone.Warning;
            Headline = "Voice is unavailable";
            Explanation =
                "AERON has no audio capture, wake-word, or speech-synthesis capability registered in this " +
                "build. The surface below is shown so the capability and its absence are explicit.";
            InputLevel = 0;
            TranscriptStatusText = "No transcript — nothing is captured or transcribed.";
            ProviderText = _aiStatus().ProviderText;

            Components.Clear();
            Components.Add(new CapabilityRowViewModel(
                "Microphone capture",
                "No capture device is opened and no audio stream is read by this application.",
                StatusTone.Warning,
                isAvailable: false));

            Components.Add(new CapabilityRowViewModel(
                "Wake word",
                "No wake-word detector is registered. The push-to-talk control cannot be armed.",
                StatusTone.Warning,
                isAvailable: false));

            Components.Add(new CapabilityRowViewModel(
                "Speech synthesis",
                "No speech-synthesis capability is registered, so AERON cannot speak a reply.",
                StatusTone.Warning,
                isAvailable: false));

            Components.Add(new CapabilityRowViewModel(
                "Speech-to-text",
                "No transcription capability is registered, so spoken input cannot become text.",
                StatusTone.Warning,
                isAvailable: false));

            Components.Add(new CapabilityRowViewModel(
                "Core runtime",
                $"The core runtime is {_lifecycle.CurrentState}; voice is unavailable independently of it.",
                _lifecycle.CurrentState == AppLifecycleState.Running ? StatusTone.Success : StatusTone.Warning,
                isAvailable: _lifecycle.CurrentState == AppLifecycleState.Running));
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(VoiceInterfaceViewModel), "Voice refresh failed.", ex);
            StateText = "Unavailable";
            StateTone = StatusTone.Error;
            Explanation = "The voice surface could not read live state: " + ex.Message;
        }

        return Task.CompletedTask;
    }
}
