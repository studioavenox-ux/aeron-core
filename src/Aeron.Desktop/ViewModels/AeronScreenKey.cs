namespace Aeron.Desktop.ViewModels;

/// <summary>
/// The seven AERON screens delivered by Mission 07. The enum is the single
/// navigation vocabulary shared by the shell, the views, and the tests.
/// </summary>
public enum AeronScreenKey
{
    /// <summary>Assistant Workspace — the primary destination.</summary>
    AssistantWorkspace = 0,

    /// <summary>Active Conversation — the live conversation surface.</summary>
    ActiveConversation = 1,

    /// <summary>Voice Interface — the voice surface.</summary>
    VoiceInterface = 2,

    /// <summary>Overview Dashboard — foundation and runtime overview.</summary>
    Overview = 3,

    /// <summary>Security Dashboard — the Owner security surface.</summary>
    Security = 4,

    /// <summary>Activity and Audit Centre — the redacted audit trail.</summary>
    Activity = 5,

    /// <summary>System Settings — configuration and storage.</summary>
    Settings = 6,
}
