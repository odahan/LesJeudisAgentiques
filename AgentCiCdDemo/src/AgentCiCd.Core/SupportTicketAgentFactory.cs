using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

namespace AgentCiCd.Core;

/// <summary>
/// Fabrique de l'agent réel.
/// Elle n'est pas utilisée par les tests CI/CD : les tests injectent un faux client déterministe.
/// </summary>
public static class SupportTicketAgentFactory
{
    public static SupportTicketAgent CreateWithOllama()
    {
        // OllamaSharp expose un IChatClient compatible avec Microsoft Agent Framework.
        // Le modèle local imposé pour la série est granite4:3b.
        IChatClient chatClient = new OllamaApiClient(
            new Uri("http://localhost:11434/"),
            "granite4:3b");

        var mafAgent = new ChatClientAgent(
            chatClient,
            new ChatClientAgentOptions
            {
                Name = "TicketTriageAgent",
                Description = "Agent de tri de tickets de support utilisé pour la démonstration CI/CD.",

                // Les instructions système ne sont pas une propriété directe de ChatClientAgentOptions.
                // Avec l'API utilisée ici, elles se placent dans ChatOptions.Instructions.
                // Cela évite l'erreur de compilation :
                // 'ChatClientAgentOptions' ne contient pas de définition pour 'Instructions'.
                ChatOptions = new ChatOptions
                {
                    Instructions = """
                    Tu es un agent de tri de tickets de support.
                    Tu réponds en français.
                    Tu respectes strictement le contrat typé demandé par l'application.
                    Tu ne déclenches aucune action externe.
                    """
                }
            });

        return new SupportTicketAgent(mafAgent);
    }
}
