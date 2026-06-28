namespace Episode011.ModeDegrade;

/// <summary>
/// Résultat commun aux deux chemins : IA nominale et fallback déterministe.
/// Le reste de l'application reçoit donc toujours le même contrat de sortie.
/// </summary>
public sealed record TriageResult(
    string Categorie,
    string Decision,
    double Confiance,
    string Explication,
    string Origine,
    string? CauseBascule);
