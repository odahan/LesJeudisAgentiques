namespace AgentCiCd.Core;

/// <summary>
/// Contrat typé que l'agent doit produire.
/// L'objectif de l'épisode est précisément de tester ce contrat sans appeler le vrai LLM.
/// </summary>
public sealed record TicketDecision(
    string Action,
    string Category,
    int RiskScore,
    string Reason);

/// <summary>
/// Résultat applicatif réellement consommé par le reste de l'application.
/// Il peut différer de la décision brute car la policy applicative reprend le contrôle.
/// </summary>
public sealed record AgentResult(
    string FinalAction,
    string Category,
    int RiskScore,
    string Reason);
