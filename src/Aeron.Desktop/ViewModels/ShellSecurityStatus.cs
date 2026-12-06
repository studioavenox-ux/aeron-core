using Aeron.Contracts;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// Builds a truthful <see cref="SecurityStatusSnapshot"/> for the case where the
/// security kernel could not be constructed. The shell needs a snapshot in every
/// case so the UI can state the failure rather than showing an empty card.
/// </summary>
public static class ShellSecurityStatus
{
    /// <summary>
    /// The snapshot used when no kernel is available. Every field states that the
    /// corresponding subsystem is unavailable; nothing is reported as healthy.
    /// </summary>
    public static SecurityStatusSnapshot Unavailable(string diagnostic, DateTimeOffset capturedAtUtc) =>
        new(
            OwnerEnrolled: false,
            OwnerSessionActive: false,
            OwnerSubjectDisplay: string.Empty,
            PolicyVersion: "Unavailable",
            AuditStatus: SecuritySubsystemStatus.Unavailable,
            AuditLastSequence: 0,
            AuditDiagnostic: diagnostic,
            ApprovalStatus: SecuritySubsystemStatus.Unavailable,
            PendingApprovals: 0,
            VaultStatus: SecuritySubsystemStatus.Unavailable,
            VaultAlgorithmSummary: diagnostic,
            EmergencyStopActive: false,
            ActiveSessionCount: 0,
            RegisteredAgentCount: 0,
            RevokedAgentCount: 0,
            CapturedAtUtc: capturedAtUtc);
}
