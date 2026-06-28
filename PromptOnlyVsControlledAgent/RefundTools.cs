using System.ComponentModel;

namespace PromptOnlyVsControlledAgent;

// Outils exposés ou utilisés autour de l'agent.
// Le premier outil est exposé à MAF : il est volontairement sans effet de bord métier.
// Le second est appelé par l'application après validation : il ne rembourse pas, il crée une demande de revue.
public static class RefundTools
{
    [Description("Évalue la politique de remboursement pour un montant donné. Cet outil ne réalise aucune action métier.")]
    public static string EvaluateRefundPolicy(
        [Description("Montant demandé pour le remboursement, en EUR.")] decimal amount)
    {
        // Trace volontaire pour la démo : elle permet de voir que MAF a bien appelé le tool.
        Console.WriteLine($"[Tool MAF] Évaluation de la politique pour {amount:0.00} EUR");

        if (amount <= RefundPolicy.AutoApprovalLimit)
        {
            return "Politique : approbation automatique possible. Risque : faible.";
        }

        if (amount <= RefundPolicy.ManualReviewLimit)
        {
            return "Politique : escalade obligatoire. Risque : moyen.";
        }

        return "Politique : revue manuelle obligatoire. Risque : élevé.";
    }

    public static string CreateRefundReviewDraft(
        string customerId,
        decimal amount,
        string reason)
    {
        // Ce tool applicatif ne déclenche pas le remboursement.
        // Il prépare seulement une trace exploitable pour une revue humaine.
        return $"Demande de revue créée pour le client {customerId}, montant {amount:0.00} EUR. Motif : {reason}";
    }
}
