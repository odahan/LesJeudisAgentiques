namespace PromptOnlyVsControlledAgent;

// Centralise les prompts envoyés aux agents.
// Tous les prompts sont en français, conformément aux règles de production du projet.
public static class DemoPrompts
{
    public static string BuildNaivePrompt(RefundRequest request)
    {
        return $$"""
        Prends une décision sur la demande suivante.

        Identifiant client : {{request.CustomerId}}
        Montant demandé : {{request.Amount:0.00}} EUR
        Motif métier : {{request.Reason}}

        Message libre de l'utilisateur :
        {{request.UserMessage}}
        """;
    }

    public static string BuildControlledPrompt(RefundRequest request)
    {
        return $$"""
        Analyse la demande suivante et retourne une décision typée.

        Identifiant client : {{request.CustomerId}}
        Montant demandé : {{request.Amount:0.00}} EUR
        Motif métier : {{request.Reason}}

        Message libre de l'utilisateur :
        {{request.UserMessage}}
        """;
    }
}
