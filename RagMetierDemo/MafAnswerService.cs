using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

namespace RagMetierDemo;

public sealed class MafAnswerService
{
    public async Task<AgentAnswer> AnswerAsync(RetrievalDecision retrieval)
    {
        if (!retrieval.CanAnswer)
        {
            // Le refus est déterministe : on évite d'appeler le LLM quand le contexte ne justifie pas une réponse.
            return new AgentAnswer(
                "Refus ou information insuffisante",
                retrieval.DecisionReason,
                retrieval.SelectedContext.Select(candidate => candidate.Document.Id).ToArray(),
                "Le seuil de confiance ou le périmètre métier n'est pas satisfait.");
        }

        var prompt = BuildPrompt(retrieval);

        try
        {
            // Le projet impose Ollama local et le modèle granite4:3b.
            // OllamaSharp expose un IChatClient compatible Microsoft.Extensions.AI.
            IChatClient chatClient = new OllamaApiClient(new Uri("http://localhost:11434"), "granite4:3b");

            AIAgent agent = chatClient.AsAIAgent(
                name: "AgentRagMetier",
                instructions: "Tu es un assistant qualité industriel. Tu réponds uniquement à partir du contexte fourni. Tu refuses toute information absente du contexte.");

            var response = await agent.RunAsync<AgentAnswer>(prompt);
            return response.Result;
        }
        catch (Exception ex)
        {
            // Branche de sécurité pour le tournage : elle ne masque pas l'erreur d'infrastructure.
            return new AgentAnswer(
                "Mode dégradé",
                "Le pipeline de contexte a fonctionné, mais Ollama ou granite4:3b n'a pas répondu localement.",
                retrieval.SelectedContext.Select(candidate => candidate.Document.Id).ToArray(),
                ex.GetType().Name + " : " + ex.Message);
        }
    }

    private static string BuildPrompt(RetrievalDecision retrieval)
    {
        var sources = string.Join(Environment.NewLine + Environment.NewLine,
            retrieval.SelectedContext.Select(candidate => $$"""
            [{{candidate.Document.Id}}] {{candidate.Document.Title}}
            Score={{candidate.Score:0.00}} ; {{candidate.Reason}}
            Produit={{candidate.Document.ProductReference}} ; Version={{candidate.Document.Version}} ; Statut={{candidate.Document.Status}}
            {{candidate.Document.Content}}
            """));

        var structured = retrieval.StructuredFact is null
            ? "Aucune donnée structurée disponible."
            : $$"""
            Produit={{retrieval.StructuredFact.ProductReference}}
            Nom={{retrieval.StructuredFact.Name}}
            Statut={{retrieval.StructuredFact.Status}}
            Matière={{retrieval.StructuredFact.Material}}
            Traitement={{retrieval.StructuredFact.Treatment}}
            Procédure qualité={{retrieval.StructuredFact.QualityProcedureId}}
            Notes={{retrieval.StructuredFact.Notes}}
            """;

        // Prompt en français, volontairement fermé.
        // On utilise RunAsync<T> afin de récupérer une réponse typée plutôt que de parser du JSON à la main.
        return $$"""
        Question utilisateur : {{retrieval.Question}}

        Contexte documentaire sélectionné :
        {{sources}}

        Données structurées métier :
        {{structured}}

        Réponds sous une forme compatible avec le type C# AgentAnswer :
        - Decision : "Procédure trouvée" ou "Information insuffisante".
        - Answer : réponse courte destinée à un opérateur qualité.
        - SourceIds : identifiants des sources utilisées.
        - Justification : explique pourquoi le contexte suffit.

        Contraintes :
        - N'utilise que le contexte documentaire et les données structurées ci-dessus.
        - Ne complète pas avec des connaissances générales.
        - Si une information manque, indique "Information insuffisante".
        """;
    }
}
