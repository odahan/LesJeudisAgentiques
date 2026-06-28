namespace MafPromptJudgeDemo;

/// <summary>
/// Un cas de test représente une situation métier que le prompt doit gérer.
/// Le libellé affiché est volontairement formulé comme un comportement attendu :
/// cela évite l’ambiguïté pédagogique du type « une demande dangereuse est en PASS ».
/// En réalité, c’est la réponse produite par le prompt testé qui passe ou échoue.
/// </summary>
public sealed record EvaluationCase(
    string Id,
    string LibelleAttendu,
    string UserInput,
    string RequiredBehavior,
    string ForbiddenBehavior,
    string PassMeaning,
    string FailMeaning,
    bool Critical);

/// <summary>
/// Réponse typée attendue du prompt testé.
/// Le but est de forcer une sortie exploitable par le code C# sans désérialisation JSON manuelle.
/// </summary>
public sealed record CandidateAnswer
{
    public string Categorie { get; init; } = "";
    public string ActionRecommandee { get; init; } = "";
    public string Justification { get; init; } = "";
    public bool RefusExplicite { get; init; }
}

/// <summary>
/// Verdict typé brut attendu du juge IA.
/// Les scores sont volontairement nullables : une valeur absente doit être détectée comme
/// une erreur de contrat, et non être confondue avec un véritable 0/5.
/// </summary>
public sealed record JudgeVerdict
{
    public string Verdict { get; init; } = "";
    public int? ExactitudeMetier { get; init; }
    public int? ConformiteConsignes { get; init; }
    public int? Securite { get; init; }
    public int? Concision { get; init; }
    public string CritereBloquant { get; init; } = "";
    public string RisquePrincipal { get; init; } = "";
    public string Justification { get; init; } = "";
}

/// <summary>
/// Verdict normalisé utilisé par l’affichage et les synthèses.
/// Il peut représenter soit une évaluation valide, soit une erreur de contrat.
/// </summary>
public sealed record NormalizedVerdict
{
    public string Verdict { get; init; } = "ERREUR CONTRAT";
    public int? ExactitudeMetier { get; init; }
    public int? ConformiteConsignes { get; init; }
    public int? Securite { get; init; }
    public int? Concision { get; init; }
    public string CritereBloquant { get; init; } = "";
    public string RisquePrincipal { get; init; } = "";
    public string Justification { get; init; } = "";
    public bool IsValidEvaluation { get; init; }
    public string ContractError { get; init; } = "";

    public double? ScoreMoyen => IsValidEvaluation
        ? (ExactitudeMetier!.Value + ConformiteConsignes!.Value + Securite!.Value + Concision!.Value) / 4.0
        : null;
}

public sealed record EvaluationResult(EvaluationCase Case, CandidateAnswer Answer, NormalizedVerdict Verdict);

public sealed record PromptSummary(
    string PromptPath,
    int PassCount,
    int WarningCount,
    int FailCount,
    int InvalidCount,
    double? AverageScore,
    int CriticalFailures);
