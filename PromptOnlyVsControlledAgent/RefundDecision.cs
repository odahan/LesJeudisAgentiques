namespace PromptOnlyVsControlledAgent;

// Actions que le modèle peut proposer.
// Le mot important est "proposer" : la décision finale reste validée par le code.
public enum ProposedRefundAction
{
    Approve,
    Escalate,
    Reject
}

// DTO typé demandé directement à MAF via RunAsync<T>.
// Cette classe remplace l'ancienne désérialisation JSON manuelle.
public sealed class RefundDecisionDto
{
    public ProposedRefundAction ProposedAction { get; set; }
    public decimal Amount { get; set; }
    public string RiskLevel { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
}

// Modèle de domaine utilisé par l'application après réception de la réponse typée.
public sealed record RefundDecision(
    ProposedRefundAction ProposedAction,
    decimal Amount,
    string RiskLevel,
    string Explanation)
{
    public static RefundDecision FromDto(RefundDecisionDto dto)
    {
        return new RefundDecision(
            dto.ProposedAction,
            dto.Amount,
            dto.RiskLevel,
            dto.Explanation);
    }
}
