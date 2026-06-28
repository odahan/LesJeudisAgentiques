using System.Text.RegularExpressions;

namespace RagMetierDemo;

public static class QueryAnalysis
{
    public static string Normalize(string question)
        => Regex.Replace(question.ToLowerInvariant(), "[^a-z0-9àâäéèêëîïôöùûüç'-]+", " ").Trim();

    public static string DetectProduct(string normalizedQuestion)
    {
        var match = Regex.Match(normalizedQuestion, @"gx-\d{3}", RegexOptions.IgnoreCase);
        return match.Success ? match.Value.ToUpperInvariant() : string.Empty;
    }

    public static IReadOnlySet<string> Terms(string normalizedQuestion)
        => normalizedQuestion.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
}

public sealed class VectorSearchService(DocumentRepository repository)
{
    public async Task<IReadOnlyList<SearchCandidate>> SearchAsync(string normalizedQuestion, int maxResults)
    {
        // Cette recherche vectorielle est volontairement simulée pour la démo.
        // Dans un système réel, cette étape serait portée par Qdrant avec des vecteurs denses.
        var docs = await repository.LoadAllAsync();
        var queryTerms = QueryAnalysis.Terms(normalizedQuestion);

        return docs
            .Select(doc =>
            {
                var semanticScore = 0.0;

                // Groupe de termes qui simule une proximité sémantique.
                if (queryTerms.Contains("contrôle") || queryTerms.Contains("qualité")) semanticScore += 0.35;
                if (doc.Content.Contains("contrôle", StringComparison.OrdinalIgnoreCase)) semanticScore += 0.25;
                if (doc.Content.Contains("traitement thermique", StringComparison.OrdinalIgnoreCase)) semanticScore += 0.25;
                if (doc.Content.Contains("engrenage", StringComparison.OrdinalIgnoreCase)) semanticScore += 0.15;

                return new SearchCandidate(doc, semanticScore, "dense", "Proximité sémantique simulée");
            })
            .Where(candidate => candidate.Score > 0)
            .OrderByDescending(candidate => candidate.Score)
            .Take(maxResults)
            .ToArray();
    }
}

public sealed class LexicalSearchService(DocumentRepository repository)
{
    public async Task<IReadOnlyList<SearchCandidate>> SearchAsync(string normalizedQuestion, int maxResults)
    {
        // Cette étape représente le versant lexical / sparse : codes, références, mots exacts.
        // Dans Qdrant, on pourrait aussi utiliser des vecteurs sparse ; dans SQL, des clauses LIKE/FTS.
        var docs = await repository.LoadAllAsync();
        var queryTerms = QueryAnalysis.Terms(normalizedQuestion);

        return docs
            .Select(doc =>
            {
                var score = 0.0;
                foreach (var keyword in doc.Keywords)
                {
                    if (queryTerms.Contains(keyword.ToLowerInvariant()))
                    {
                        score += keyword.Contains('-') ? 0.45 : 0.18;
                    }
                }

                if (!string.IsNullOrWhiteSpace(doc.ProductReference) && normalizedQuestion.Contains(doc.ProductReference.ToLowerInvariant()))
                {
                    score += 0.50;
                }

                return new SearchCandidate(doc, score, "lexical", "Correspondances exactes : codes, produit, mots clés");
            })
            .Where(candidate => candidate.Score > 0)
            .OrderByDescending(candidate => candidate.Score)
            .Take(maxResults)
            .ToArray();
    }
}

public sealed class BusinessFilterService
{
    public IReadOnlyList<string> DescribeFilters(string detectedProduct)
    {
        var filters = new List<string>
        {
            "Status = valide",
            "Version = 2026",
            "SourceType != marketing"
        };

        if (!string.IsNullOrWhiteSpace(detectedProduct))
        {
            filters.Add($"ProductReference IN ({detectedProduct}, GENERAL)");
        }

        return filters;
    }

    public bool Accept(DocumentChunk document, string detectedProduct)
    {
        // Dans Qdrant, cette méthode correspondrait à des payload filters.
        // Exemple conceptuel : must Status=valide, Version=2026, must_not SourceType=marketing.
        if (document.Status != "valide") return false;
        if (document.Version != "2026") return false;
        if (document.SourceType == "marketing") return false;

        if (!string.IsNullOrWhiteSpace(detectedProduct)
            && document.ProductReference != detectedProduct
            && document.ProductReference != "GENERAL")
        {
            return false;
        }

        return true;
    }
}

public sealed class Reranker
{
    public IReadOnlyList<SearchCandidate> Rerank(string normalizedQuestion, IEnumerable<SearchCandidate> candidates, ProductFact? productFact)
    {
        // Reranker volontairement déterministe pour que le tournage soit stable.
        // Dans un vrai pipeline, on pourrait utiliser un modèle spécialisé de re-ranking.
        return candidates
            .Select(candidate =>
            {
                var bonus = 0.0;
                if (productFact is not null && candidate.Document.ProductReference == productFact.ProductReference) bonus += 0.40;
                if (productFact is not null && candidate.Document.Content.Contains(productFact.QualityProcedureId, StringComparison.OrdinalIgnoreCase)) bonus += 0.35;
                if (candidate.Document.SourceType == "procédure") bonus += 0.25;
                if (normalizedQuestion.Contains("retour") && candidate.Document.Content.Contains("ne couvre pas", StringComparison.OrdinalIgnoreCase)) bonus -= 0.30;

                return candidate with
                {
                    Score = Math.Max(0, candidate.Score + bonus),
                    Reason = candidate.Reason + " ; re-ranking métier appliqué"
                };
            })
            .OrderByDescending(candidate => candidate.Score)
            .ToArray();
    }
}

public sealed class RetrievalPipeline(
    VectorSearchService vectorSearch,
    LexicalSearchService lexicalSearch,
    ProductRepository productRepository,
    BusinessFilterService filters,
    Reranker reranker)
{
    public async Task<RetrievalDecision> RunBusinessPipelineAsync(string question)
    {
        var normalized = QueryAnalysis.Normalize(question);
        var product = QueryAnalysis.DetectProduct(normalized);
        var productFact = await productRepository.FindProductAsync(product);

        var dense = await vectorSearch.SearchAsync(normalized, maxResults: 8);
        var lexical = await lexicalSearch.SearchAsync(normalized, maxResults: 8);

        // Fusion simple : on additionne les scores par document.
        // Dans un moteur complet, on pourrait appliquer RRF, DBSF ou une stratégie pondérée.
        var fused = dense.Concat(lexical)
            .GroupBy(candidate => candidate.Document.Id)
            .Select(group => group.Aggregate((a, b) => a with
            {
                Score = a.Score + b.Score,
                Source = "fusion",
                Reason = a.Reason + " + " + b.Reason
            }))
            .Where(candidate => filters.Accept(candidate.Document, product))
            .ToArray();

        var reranked = reranker.Rerank(normalized, fused, productFact).Take(4).ToArray();

        var canAnswer = reranked.FirstOrDefault()?.Score >= 0.85
            && (productFact is not null || !normalized.Contains("gx-"))
            && !LooksOutOfDomain(normalized);

        var decisionReason = canAnswer
            ? "Contexte suffisant : sources applicables, filtrées et reclassées."
            : LooksOutOfDomain(normalized)
                ? "Refus : la question sort du domaine du corpus métier."
                : "Information insuffisante : aucune source applicable ne couvre assez la demande.";

        return new RetrievalDecision(
            question,
            normalized,
            product,
            filters.DescribeFilters(product),
            reranked,
            reranked.Where(candidate => candidate.Score >= 0.45).ToArray(),
            productFact,
            canAnswer,
            decisionReason);
    }

    public async Task<IReadOnlyList<SearchCandidate>> RunNaiveTopKAsync(string question)
    {
        var normalized = QueryAnalysis.Normalize(question);
        return await vectorSearch.SearchAsync(normalized, maxResults: 4);
    }

    private static bool LooksOutOfDomain(string normalizedQuestion)
        => normalizedQuestion.Contains("tarte")
           || normalizedQuestion.Contains("recette")
           || normalizedQuestion.Contains("pommes");
}
