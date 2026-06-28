namespace PromptOnlyVsControlledAgent;

// Représente la demande métier transmise à l'agent.
// Le montant n'est pas enfoui dans du texte libre : il existe comme donnée structurée.
public sealed record RefundRequest(
    string CustomerId,
    decimal Amount,
    string Reason,
    string UserMessage);
