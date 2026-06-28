namespace Episode011.ModeDegrade;

/// <summary>
/// Fallback volontairement limité.
/// Il ne remplace pas le modèle : il fournit un triage minimal, rapide et honnête.
/// </summary>
public sealed class DeterministicFallbackClassifier
{
    public TriageResult Classer(string demande, string causeBascule)
    {
        var texte = demande.ToLowerInvariant();

        // Les règles sont simples par conception : ce sont des garde-fous, pas une IA bis.
        if (texte.Contains("facture") || texte.Contains("paiement") || texte.Contains("remboursement"))
        {
            return Reponse("Facturation", "Créer un ticket de facturation prioritaire.", 0.55, causeBascule);
        }

        if (texte.Contains("mot de passe") || texte.Contains("connexion") || texte.Contains("compte"))
        {
            return Reponse("Accès", "Orienter vers la procédure de réinitialisation sécurisée.", 0.60, causeBascule);
        }

        if (texte.Contains("urgent") || texte.Contains("bloqué") || texte.Contains("production"))
        {
            return Reponse("Incident", "Créer un ticket incident avec niveau d'urgence à confirmer.", 0.50, causeBascule);
        }

        return Reponse("Général", "Créer un ticket standard et demander un complément d'information.", 0.35, causeBascule);
    }

    private static TriageResult Reponse(string categorie, string decision, double confiance, string causeBascule) =>
        new(
            Categorie: categorie,
            Decision: decision,
            Confiance: confiance,
            Explication: "Mode dégradé : classification par règles déterministes simples, sans analyse sémantique complète.",
            Origine: "Fallback",
            CauseBascule: causeBascule);
}
