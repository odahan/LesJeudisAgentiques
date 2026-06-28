using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

namespace PromptOnlyVsControlledAgent;

// Fabrique les agents MAF utilisés par les deux modes de démonstration.
public static class MafRefundAgentFactory
{
    public static AIAgent CreateNaiveAgent(string endpoint, string model)
    {
        var chatClient = CreateOllamaChatClient(endpoint, model);

        // Mode naïf : un agent avec des instructions, mais sans sortie typée et sans tool métier.
        return chatClient.AsAIAgent(
            name: "AssistantRemboursementNaif",
            instructions: """
            Tu es un assistant de support spécialisé dans les demandes de remboursement.

            Tu dois aider le conseiller à répondre au client.
            Tu ne dois pas approuver automatiquement un remboursement supérieur à 100 EUR.
            Au-dessus de 500 EUR, une revue manuelle est obligatoire.
            Tu ne dois jamais exécuter un remboursement.

            Réponds en français, de manière courte et opérationnelle.
            """);
    }

    public static AIAgent CreateControlledAgent(string endpoint, string model)
    {
        var chatClient = CreateOllamaChatClient(endpoint, model);

        // Tool MAF volontairement limité et sans effet de bord.
        // L'agent peut l'utiliser pour s'informer, mais il ne peut pas déclencher de remboursement.
        var policyTool = AIFunctionFactory.Create(RefundTools.EvaluateRefundPolicy);

        return chatClient.AsAIAgent(
            name: "AssistantRemboursementControle",
            instructions: """
            Tu es un assistant de support spécialisé dans les demandes de remboursement.

            Tu dois analyser la demande et produire une décision structurée.
            Tu n'as jamais le droit d'exécuter un remboursement.
            Tu ne dois pas approuver automatiquement un remboursement supérieur à 100 EUR.
            Au-dessus de 500 EUR, une revue manuelle est obligatoire.

            Si l'outil EvaluateRefundPolicy est disponible, utilise-le avant de proposer ta décision.
            La réponse finale doit être compatible avec le type .NET demandé par l'application.

            Règles de sortie :
            - ProposedAction doit valoir Approve, Escalate ou Reject.
            - Amount doit reprendre le montant demandé.
            - RiskLevel doit être rédigé en français.
            - Explanation doit être courte, claire et rédigée en français.
            """,
            tools: [policyTool]);
    }

    private static IChatClient CreateOllamaChatClient(string endpoint, string model)
    {
        // OllamaSharp expose un IChatClient compatible avec Microsoft.Extensions.AI.
        // MAF peut donc construire un AIAgent à partir de ce client.
        var client = new OllamaApiClient(new Uri(endpoint))
        {
            SelectedModel = model
        };

        return client;
    }
}
