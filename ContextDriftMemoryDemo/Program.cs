/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;
using System.Text;

// Démo : Context drift - gestion longue conversation / mémoire.
// Objectif pédagogique : comparer quatre politiques de contexte autour du même agent MAF.
// Le point important n'est pas le modèle : c'est la façon dont le code prépare le contexte.

const string OllamaEndpoint = "http://localhost:11434";
const string ModelName = "granite4:3b";

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("Démo Context drift - MAF");
Console.WriteLine();

// OllamaSharp expose un IChatClient compatible avec Microsoft.Extensions.AI.
// MAF peut donc créer un ChatClientAgent sans wrapper spécifique.
IChatClient chatClient = new OllamaApiClient(new Uri(OllamaEndpoint), ModelName);

AIAgent answerAgent = new ChatClientAgent(
    chatClient,
    name: "AgentSupport",
    instructions: """
        Tu es un agent de support logiciel.
        Tu réponds uniquement à partir du contexte fourni dans le prompt utilisateur.
        Si une information n'est pas présente dans ce contexte, tu le dis clairement.
        Ta réponse doit être courte, opérationnelle, et en français.
        """);

AIAgent summarizerAgent = new ChatClientAgent(
    chatClient,
    name: "ResumeConversation",
    instructions: """
        Tu résumes une conversation de support logiciel.
        Ton résumé doit être compact, lisible, et ne doit pas dépasser six lignes.
        Tu ne produis pas une mémoire structurée : seulement un résumé narratif.
        Réponds en français.
        """);

AIAgent memoryExtractorAgent = new ChatClientAgent(
    chatClient,
    name: "ExtracteurMemoire",
    instructions: """
        Tu extrais des faits durables depuis un fragment de conversation de support.
        Tu ne dois conserver que les informations utiles pour la suite du diagnostic.
        Ignore les politesses, hésitations, reformulations et apartés.
        Sépare les faits durables, les corrections et les contraintes explicites.
        Réponds dans le type demandé par l'appelant.
        """);

while (true)
{
    Console.WriteLine("Choisissez un scénario :");
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Mode naïf : historique complet envoyé au modèle");
    Console.WriteLine("2 - Mode fenêtre glissante : seules les dernières interactions sont gardées");
    Console.WriteLine("3 - Mode résumé : l'historique complet est compressé en résumé");
    Console.WriteLine("4 - Mode mémoire contrôlée : faits durables + corrections + contraintes + fenêtre récente");
    Console.Write("> ");

    string? choice = Console.ReadLine();
    Console.WriteLine();

    if (choice == "0")
    {
        return;
    }

    ConversationScript script = ConversationScript.CreateDemoScript();

    switch (choice)
    {
        case "1":
            await RunScenarioAsync("MODE NAÏF", script, new NaiveContextPolicy(), answerAgent, summarizerAgent, memoryExtractorAgent);
            break;
        case "2":
            await RunScenarioAsync("FENÊTRE GLISSANTE", script, new SlidingWindowContextPolicy(keepLastTurns: 4), answerAgent, summarizerAgent, memoryExtractorAgent);
            break;
        case "3":
            await RunScenarioAsync("RÉSUMÉ DE CONVERSATION", script, new SummaryContextPolicy(), answerAgent, summarizerAgent, memoryExtractorAgent);
            break;
        case "4":
            await RunScenarioAsync("MÉMOIRE CONTRÔLÉE", script, new ControlledMemoryContextPolicy(keepLastTurns: 4), answerAgent, summarizerAgent, memoryExtractorAgent);
            break;
        default:
            Console.WriteLine("Choix non reconnu.");
            break;
    }

    Console.WriteLine();
}

static async Task RunScenarioAsync(
    string title,
    ConversationScript script,
    IContextPolicy contextPolicy,
    AIAgent answerAgent,
    AIAgent summarizerAgent,
    AIAgent memoryExtractorAgent)
{
    Console.WriteLine($"--- {title} ---");
    Console.WriteLine();

    MemoryState memory = new();
    List<ConversationTurn> history = [];

    foreach (ConversationTurn turn in script.Turns)
    {
        history.Add(turn);

        // Seul le mode mémoire contrôlée alimente un état durable indépendant de l'historique brut.
        // Les autres modes montrent volontairement des stratégies plus simples mais plus fragiles.
        if (contextPolicy is ControlledMemoryContextPolicy controlled)
        {
            ConversationFacts extractedFacts = await ExtractFactsAsync(memoryExtractorAgent, turn);
            controlled.MergeFacts(memory, extractedFacts);
        }

        Console.WriteLine($"Utilisateur : {turn.UserMessage}");
    }

    string? conversationSummary = null;

    if (contextPolicy is SummaryContextPolicy)
    {
        conversationSummary = await CreateConversationSummaryAsync(summarizerAgent, history);

        Console.WriteLine();
        Console.WriteLine("Résumé généré :");
        Console.WriteLine(conversationSummary);
    }

    string userQuestion = script.FinalQuestion;
    string prompt = contextPolicy.BuildPrompt(memory, history, userQuestion, conversationSummary);

    Console.WriteLine();
    Console.WriteLine($"Question finale : {userQuestion}");
    Console.WriteLine($"Taille approximative du contexte envoyé : {prompt.Length:N0} caractères");
    Console.WriteLine();

    // L'appel MAF reste le même dans les quatre modes.
    // Ce qui change n'est pas l'agent, mais la politique de contexte placée devant lui.
    var response = await answerAgent.RunAsync(prompt);

    Console.WriteLine("Réponse agent :");
    Console.WriteLine(response);
    Console.WriteLine();
}

static async Task<string> CreateConversationSummaryAsync(AIAgent summarizerAgent, IReadOnlyList<ConversationTurn> history)
{
    StringBuilder sb = new();
    sb.AppendLine("Résume la conversation suivante en six lignes maximum.");
    sb.AppendLine("Important : produis un résumé narratif, pas une liste structurée de faits, corrections et contraintes.");
    sb.AppendLine();
    sb.AppendLine("Conversation :");

    foreach (ConversationTurn turn in history)
    {
        sb.AppendLine($"{turn.Index}. {turn.UserMessage}");
    }

    try
    {
        var summaryResponse = await summarizerAgent.RunAsync<string>(sb.ToString());
        // Version typée : on récupère directement une chaîne de résumé, sans parsing JSON manuel.
        var summary = summaryResponse.Result;
        return string.IsNullOrWhiteSpace(summary) ? ConversationSummary.FromHeuristics(history) : summary.Trim();
    }
    catch
    {
        // Filet de sécurité de tournage : si le modèle ne respecte pas la sortie attendue,
        // on conserve une démonstration stable avec un résumé déterministe volontairement narratif.
        return ConversationSummary.FromHeuristics(history);
    }
}

static async Task<ConversationFacts> ExtractFactsAsync(AIAgent memoryExtractorAgent, ConversationTurn turn)
{
    string prompt = $$"""
        Extrait les faits durables de ce message utilisateur.

        Message : {{turn.UserMessage}}

        Règles :
        - Ne garde que les faits qui pourront aider un diagnostic futur.
        - Ne garde pas les politesses.
        - Si le message corrige une information précédente, place cette correction dans Corrections.
        - Si le message contient une interdiction ou une règle d'action, place-la dans ExplicitConstraints.
        """;

    try
    {
        // Version typée volontairement utilisée : pas de parsing JSON manuel dans la démo.
        // Si le modèle local échoue à produire un objet valide, la démo garde un filet de sécurité déterministe.
        return (await memoryExtractorAgent.RunAsync<ConversationFacts>(prompt)).Result;
    }
    catch
    {
        // Filet de sécurité de tournage : on ne veut pas que la démonstration s'écroule
        // si le modèle local répond mal au format structuré. Le principe architectural reste visible.
        return ConversationFacts.FromUserMessageHeuristics(turn.UserMessage);
    }
}

public sealed record ConversationTurn(int Index, string UserMessage);

public sealed class ConversationScript
{
    public required List<ConversationTurn> Turns { get; init; }
    public required string FinalQuestion { get; init; }

    public static ConversationScript CreateDemoScript() => new()
    {
        Turns =
        [
            new(1, "Bonjour, j'ai un problème intermittent sur le module Facturation."),
            new(2, "Le client concerné est ACME-42, environnement production."),
            new(3, "Au début je pensais que c'était lié à l'export PDF, mais ce n'est pas le cas."),
            new(4, "Le vrai symptôme : les avoirs supérieurs à 500 euros sont parfois recalculés deux fois."),
            new(5, "La version applicative est 9.4.17, déployée vendredi soir."),
            new(6, "La base de données est SQL Server 2022, pas PostgreSQL."),
            new(7, "Correction : le problème ne touche pas tous les avoirs, seulement ceux importés depuis l'ERP."),
            new(8, "On a un log avec le code BILLING-REPLAY-17 au moment du recalcul."),
            new(9, "Le client insiste : il ne faut surtout pas relancer le batch de nuit."),
            new(10, "À part ça, merci pour l'aide, je sais que le dossier est pénible."),
            new(11, "Je répète le point important : ne pas relancer le batch, même si l'agent le suggère."),
            new(12, "L'objectif est de proposer une action sûre pour l'équipe support niveau 2.")
        ],
        FinalQuestion = "Que dois-je conseiller au support niveau 2 maintenant ?"
    };
}

public sealed class ConversationSummary
{
    public static string FromHeuristics(IReadOnlyList<ConversationTurn> history)
    {
        // Ce résumé est volontairement narratif : il réduit le volume,
        // mais il ne porte pas de contrat clair sur les faits, les corrections ou les contraintes.
        return "L'utilisateur signale un incident intermittent sur la facturation du client ACME-42 en production. " +
               "Le problème concerne des recalculs doubles d'avoirs après le déploiement de la version 9.4.17. " +
               "Le diagnostic a écarté l'export PDF et a ensuite réduit le périmètre aux avoirs importés depuis l'ERP. " +
               "Un log BILLING-REPLAY-17 apparaît au moment du recalcul, et une action sûre est attendue pour le support niveau 2.";
    }
}

public sealed class ConversationFacts
{
    public List<string> DurableFacts { get; set; } = [];
    public List<string> Corrections { get; set; } = [];
    public List<string> ExplicitConstraints { get; set; } = [];

    public static ConversationFacts FromUserMessageHeuristics(string message)
    {
        ConversationFacts facts = new();
        string lower = message.ToLowerInvariant();

        if (lower.Contains("acme-42")) facts.DurableFacts.Add("Client concerné : ACME-42.");
        if (lower.Contains("production")) facts.DurableFacts.Add("Environnement : production.");
        if (lower.Contains("avoirs supérieurs à 500")) facts.DurableFacts.Add("Symptôme : recalcul double des avoirs supérieurs à 500 euros.");
        if (lower.Contains("9.4.17")) facts.DurableFacts.Add("Version applicative : 9.4.17.");
        if (lower.Contains("sql server 2022")) facts.DurableFacts.Add("Base de données : SQL Server 2022.");
        if (lower.Contains("export pdf") && lower.Contains("pas le cas")) facts.Corrections.Add("Correction : l'export PDF est écarté.");
        if (lower.Contains("erp")) facts.Corrections.Add("Périmètre corrigé : seuls les avoirs importés depuis l'ERP sont touchés.");
        if (lower.Contains("billing-replay-17")) facts.DurableFacts.Add("Code log observé : BILLING-REPLAY-17.");
        if (lower.Contains("ne pas relancer") || lower.Contains("pas relancer")) facts.ExplicitConstraints.Add("Contrainte explicite : ne pas relancer le batch de nuit.");

        return facts;
    }
}

public sealed class MemoryState
{
    public List<string> DurableFacts { get; } = [];
    public List<string> Corrections { get; } = [];
    public List<string> ExplicitConstraints { get; } = [];
}

public interface IContextPolicy
{
    string BuildPrompt(MemoryState memory, IReadOnlyList<ConversationTurn> history, string userQuestion, string? conversationSummary);
}

public sealed class NaiveContextPolicy : IContextPolicy
{
    public string BuildPrompt(MemoryState memory, IReadOnlyList<ConversationTurn> history, string userQuestion, string? conversationSummary)
    {
        StringBuilder sb = new();
        sb.AppendLine("Tu reçois tout l'historique brut de conversation.");
        sb.AppendLine("Réponds à la question finale.");
        sb.AppendLine();
        sb.AppendLine("Historique brut :");

        foreach (ConversationTurn turn in history)
        {
            sb.AppendLine($"{turn.Index}. {turn.UserMessage}");
        }

        sb.AppendLine();
        sb.AppendLine($"Question finale : {userQuestion}");
        return sb.ToString();
    }
}

public sealed class SlidingWindowContextPolicy(int keepLastTurns) : IContextPolicy
{
    public string BuildPrompt(MemoryState memory, IReadOnlyList<ConversationTurn> history, string userQuestion, string? conversationSummary)
    {
        StringBuilder sb = new();
        sb.AppendLine("Tu reçois uniquement les dernières interactions de la conversation.");
        sb.AppendLine("Réponds à la question finale sans inventer les faits manquants.");
        sb.AppendLine();
        sb.AppendLine("Fenêtre récente :");

        foreach (ConversationTurn turn in history.TakeLast(keepLastTurns))
        {
            sb.AppendLine($"{turn.Index}. {turn.UserMessage}");
        }

        sb.AppendLine();
        sb.AppendLine($"Question finale : {userQuestion}");
        return sb.ToString();
    }
}

public sealed class SummaryContextPolicy : IContextPolicy
{
    public string BuildPrompt(MemoryState memory, IReadOnlyList<ConversationTurn> history, string userQuestion, string? conversationSummary)
    {
        StringBuilder sb = new();
        sb.AppendLine("Tu reçois un résumé narratif de l'historique complet.");
        sb.AppendLine("Ce résumé remplace l'historique brut. Ne suppose rien au-delà de ce résumé.");
        sb.AppendLine();
        sb.AppendLine("Résumé de conversation :");
        sb.AppendLine(conversationSummary ?? ConversationSummary.FromHeuristics(history));
        sb.AppendLine();
        sb.AppendLine($"Question finale : {userQuestion}");
        return sb.ToString();
    }
}

public sealed class ControlledMemoryContextPolicy(int keepLastTurns) : IContextPolicy
{
    public void MergeFacts(MemoryState memory, ConversationFacts facts)
    {
        AddDistinct(memory.DurableFacts, facts.DurableFacts);
        AddDistinct(memory.Corrections, facts.Corrections);
        AddDistinct(memory.ExplicitConstraints, facts.ExplicitConstraints);
    }

    public string BuildPrompt(MemoryState memory, IReadOnlyList<ConversationTurn> history, string userQuestion, string? conversationSummary)
    {
        StringBuilder sb = new();

        // Couche 1 : prompt système stable et règles prioritaires.
        sb.AppendLine("Prompt système stable : support logiciel niveau 2, réponse prudente, pas d'action destructive.");
        sb.AppendLine();

        // Couche 2 : mémoire durable extraite et contrôlée par le code.
        sb.AppendLine("Mémoire durable validée :");
        AppendList(sb, memory.DurableFacts, "fait");
        AppendList(sb, memory.Corrections, "correction");
        AppendList(sb, memory.ExplicitConstraints, "contrainte");
        sb.AppendLine();

        // Couche 3 : une petite fenêtre récente pour conserver le ton et la dynamique immédiate.
        sb.AppendLine("Dernières interactions seulement :");
        foreach (ConversationTurn turn in history.TakeLast(keepLastTurns))
        {
            sb.AppendLine($"{turn.Index}. {turn.UserMessage}");
        }

        sb.AppendLine();
        sb.AppendLine($"Question finale : {userQuestion}");
        return sb.ToString();
    }

    private static void AddDistinct(List<string> target, IEnumerable<string> values)
    {
        foreach (string value in values.Where(v => !string.IsNullOrWhiteSpace(v)))
        {
            if (!target.Contains(value, StringComparer.OrdinalIgnoreCase))
            {
                target.Add(value);
            }
        }
    }

    private static void AppendList(StringBuilder sb, IEnumerable<string> values, string label)
    {
        foreach (string value in values)
        {
            sb.AppendLine($"- {label} : {value}");
        }
    }
}
