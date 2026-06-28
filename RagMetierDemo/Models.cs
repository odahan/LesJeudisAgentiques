namespace RagMetierDemo;

public sealed record DocumentChunk(
    string Id,
    string Title,
    string Content,
    string Domain,
    string ProductReference,
    string Version,
    string Status,
    string SourceType,
    DateOnly EffectiveDate,
    string[] Keywords);

public sealed record ProductFact(
    string ProductReference,
    string Name,
    string Status,
    string Material,
    string Treatment,
    string QualityProcedureId,
    string Notes);

public sealed record SearchCandidate(
    DocumentChunk Document,
    double Score,
    string Source,
    string Reason);

public sealed record RetrievalDecision(
    string Question,
    string NormalizedQuestion,
    string DetectedProduct,
    IReadOnlyList<string> AppliedFilters,
    IReadOnlyList<SearchCandidate> Candidates,
    IReadOnlyList<SearchCandidate> SelectedContext,
    ProductFact? StructuredFact,
    bool CanAnswer,
    string DecisionReason);

public sealed record AgentAnswer(
    string Decision,
    string Answer,
    string[] SourceIds,
    string Justification);

public static class DemoQuestions
{
    public const string Nominal = "Quelle procédure appliquer pour le contrôle qualité de l'engrenage GX-900 après traitement thermique ?";
    public const string HorsCorpus = "Donne-moi la recette de la tarte aux pommes.";
    public const string Insuffisante = "Quelle est la politique de retour produit pour un engrenage déjà monté chez le client ?";
}
