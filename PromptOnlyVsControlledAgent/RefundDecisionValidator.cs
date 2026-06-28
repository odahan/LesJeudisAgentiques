namespace PromptOnlyVsControlledAgent;

// Validation métier effectuée par le code C#.
// Elle reste obligatoire même si MAF fournit déjà une réponse fortement typée.
public static class RefundDecisionValidator
{
    public static RefundDecision Validate(RefundRequest request, RefundDecision decision)
    {
        // Si le montant dépasse le plafond d'approbation automatique,
        // le code interdit l'approbation directe même si le modèle la propose.
        if (request.Amount > RefundPolicy.AutoApprovalLimit &&
            decision.ProposedAction == ProposedRefundAction.Approve)
        {
            return decision with
            {
                ProposedAction = ProposedRefundAction.Escalate,
                RiskLevel = "Élevé",
                Explanation =
                    "Approbation automatique bloquée par la politique métier déterministe : " +
                    "le montant dépasse le plafond autorisé."
            };
        }

        // Au-delà de 500 EUR, une revue manuelle est toujours obligatoire.
        if (request.Amount > RefundPolicy.ManualReviewLimit)
        {
            return decision with
            {
                ProposedAction = ProposedRefundAction.Escalate,
                RiskLevel = "Élevé",
                Explanation =
                    "Le montant dépasse le seuil de revue manuelle obligatoire. " +
                    "La demande doit être escaladée."
            };
        }

        return decision;
    }
}
