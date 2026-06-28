using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;
using Polly;
using Polly.Timeout;

namespace Episode011.ModeDegrade;

/// <summary>
/// Façade de résilience autour de l'agent MAF.
/// Le code métier n'appelle pas directement le modèle : il passe par cette classe.
/// </summary>
public sealed class ResilientAgentTriageService
{
    private const string ModeleOllama = "granite4:3b";

    // Un timeout de 4 secondes est trop agressif pour un LLM local.
    // Au premier appel, Ollama peut devoir charger le modèle en mémoire ; ce n'est pas une panne métier.
    private static readonly TimeSpan TimeoutNominal = TimeSpan.FromSeconds(60);

    // La simulation de timeout garde un seuil court afin que la démo reste nette et rapide.
    private static readonly TimeSpan TimeoutSimulation = TimeSpan.FromSeconds(2);

    private readonly DeterministicFallbackClassifier _fallback = new();
    private readonly ResiliencePipeline<TriageResult> _pipelineNominal;
    private readonly ResiliencePipeline<TriageResult> _pipelineSimulationTimeout;

    public ResilientAgentTriageService()
    {
        // On sépare volontairement le timeout réel du timeout de démonstration.
        // Le cas 1 doit tester le comportement nominal, pas provoquer artificiellement un fallback.
        _pipelineNominal = CreerPipeline(TimeoutNominal);
        _pipelineSimulationTimeout = CreerPipeline(TimeoutSimulation);
    }

    public async Task<TriageResult> ClasserAsync(string demande, ScenarioDemo scenario, CancellationToken cancellationToken)
    {
        if (scenario == ScenarioDemo.FallbackDirect)
        {
            return _fallback.Classer(demande, "Fallback demandé explicitement pour la démonstration.");
        }

        var pipeline = scenario == ScenarioDemo.TimeoutSimule
            ? _pipelineSimulationTimeout
            : _pipelineNominal;

        try
        {
            // Le pipeline garde le contrôle du temps maximal accordé à l'IA.
            return await pipeline.ExecuteAsync(
                async token => await AppelerAgentAsync(demande, scenario, token),
                cancellationToken);
        }
        catch (TimeoutRejectedException ex)
        {
            return _fallback.Classer(demande, $"Timeout contrôlé : {ex.Message}");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return _fallback.Classer(demande, "Annulation interne de l'appel IA.");
        }
        catch (Exception ex)
        {
            // En production, il faut loguer l'exception complète avec un identifiant de corrélation.
            return _fallback.Classer(demande, $"Erreur IA captée : {ex.GetType().Name}");
        }
    }

    private static ResiliencePipeline<TriageResult> CreerPipeline(TimeSpan timeout) =>
        new ResiliencePipelineBuilder<TriageResult>()
            .AddTimeout(new TimeoutStrategyOptions
            {
                Timeout = timeout
            })
            .Build();

    private async Task<TriageResult> AppelerAgentAsync(string demande, ScenarioDemo scenario, CancellationToken cancellationToken)
    {
        // Les scénarios simulés rendent la démo stable pendant le tournage.
        if (scenario == ScenarioDemo.TimeoutSimule)
        {
            // Cette attente dépasse volontairement le timeout court de simulation.
            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
        }

        if (scenario == ScenarioDemo.OllamaIndisponibleSimule)
        {
            throw new HttpRequestException("Simulation : Ollama indisponible.");
        }

        if (scenario == ScenarioDemo.SortieInvalideSimulee)
        {
            throw new InvalidOperationException("Simulation : sortie structurée invalide.");
        }

        // OllamaSharp expose un IChatClient compatible Microsoft.Extensions.AI.
        IChatClient chatClient = new OllamaApiClient(new Uri("http://localhost:11434"), ModeleOllama);

        // MAF crée un agent à partir du client chat.
        // Les instructions sont en français pour garder la démo cohérente.
        AIAgent agent = chatClient.AsAIAgent(
            instructions: """
            Tu es un agent de triage pour demandes de support logiciel.
            Réponds uniquement avec une sortie structurée compatible avec le type demandé.
            N'invente pas de règle métier.
            Si la demande est ambiguë, choisis la catégorie Général avec une confiance faible.
            Les catégories autorisées sont : Accès, Facturation, Incident, Général.
            """);

        // RunAsync<T> demande au framework une réponse typée.
        // Cette ligne évite que le reste de l'application dépende d'un texte libre fragile.
        AgentResponse<TriageResult> response = await agent.RunAsync<TriageResult>(
            $"Classe cette demande utilisateur : {demande}",
            cancellationToken: cancellationToken);

        var result = response.Result;

        // Validation applicative minimale : une sortie typée peut rester sémantiquement insuffisante.
        if (string.IsNullOrWhiteSpace(result.Categorie) || string.IsNullOrWhiteSpace(result.Decision))
        {
            throw new InvalidOperationException("La réponse IA ne respecte pas le contrat applicatif minimal.");
        }

        return result with
        {
            Origine = "IA",
            CauseBascule = null
        };
    }
}
