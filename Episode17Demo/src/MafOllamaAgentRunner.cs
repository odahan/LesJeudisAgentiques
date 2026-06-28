using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

namespace MafPromptJudgeDemo;

/// <summary>
/// Cette classe concentre l’intégration MAF + OllamaSharp.
/// Le reste du programme ne connaît ni Ollama, ni MAF : il dépend seulement d’une méthode typée.
/// </summary>
public sealed class MafOllamaAgentRunner
{
    private readonly Uri _endpoint;
    private readonly string _model;

    public MafOllamaAgentRunner(Uri endpoint, string model)
    {
        _endpoint = endpoint;
        _model = model;
    }

    public async Task<T> RunAsync<T>(string instructions, string userPrompt, CancellationToken cancellationToken = default)
        where T : class
    {
        // OllamaApiClient implémente IChatClient. MAF peut donc construire un agent à partir de cette abstraction.
        IChatClient chatClient = new OllamaApiClient(_endpoint, _model);

        // Les instructions sont séparées du prompt utilisateur afin de conserver des rôles clairs.
        AIAgent agent = chatClient.AsAIAgent(instructions: instructions);

        // On utilise volontairement la forme générique typée.
        // Point important : RunAsync<T> retourne un résultat d’exécution MAF.
        // La valeur métier typée se trouve dans Result, elle n’est pas le retour direct de RunAsync<T>.
        var runResult = await agent.RunAsync<T>(userPrompt, cancellationToken: cancellationToken);

        return runResult.Result
            ?? throw new InvalidOperationException($"L’agent n’a retourné aucun résultat typé exploitable pour {typeof(T).Name}.");
    }
}
