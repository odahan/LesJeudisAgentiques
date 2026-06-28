/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;
using System.Text.Json;

// Épisode 18 - Du POC agentique à la prod : un pas de géant
// Cette démo est volontairement courte : elle oppose une sortie POC utile
// à une checklist d’industrialisation nécessaire avant toute production.

const string ModelName =  "mistral:latest"; // "granite4:3b";
var endpoint = new Uri("http://localhost:11434");

// OllamaApiClient expose un IChatClient compatible avec Microsoft.Extensions.AI.
// Agent Framework peut donc envelopper ce client sous forme d’AIAgent.
IChatClient chatClient = new OllamaApiClient(endpoint, ModelName);
AIAgent agent = chatClient.AsAIAgent(
    instructions: """
    Tu es un assistant de triage de support technique.
    Tu réponds en français.
    Tu dois produire une analyse structurée, prudente et exploitable.
    Tu ne dois jamais inventer un résultat d’action technique.
    Si une information manque, indique clairement l’incertitude.
    """);

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== Du POC agentique à la production ===");
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Démo POC");
    Console.WriteLine("2 - Chemin production");
    Console.WriteLine("3 - Afficher checklist d’industrialisation");
    Console.Write("Choix : ");

    var choice = Console.ReadLine();
    Console.WriteLine();

    switch (choice)
    {
        case "0":
            return;
        case "1":
            await RunPocDemoAsync(agent);
            break;
        case "2":
            DisplayProductionPath();
            break;
        case "3":
            DisplayIndustrializationChecklist();
            break;
        default:
            Console.WriteLine("Choix inconnu.");
            break;
    }
}

static async Task RunPocDemoAsync(AIAgent agent)
{
    Console.WriteLine("=== Version POC : triage d’une demande support ===");

    var supportRequest = """
    Client : société AltaNova.
    Message : Depuis la mise à jour de ce matin, les exports PDF échouent pour les dossiers
    contenant plus de 50 pièces jointes. Les utilisateurs peuvent encore consulter les dossiers,
    mais les équipes comptables sont bloquées pour l’envoi de fin de mois.
    """;

    var prompt = $$"""
    Analyse la demande support suivante comme dans un POC de triage.

    Demande :
    {{supportRequest}}

    Retour attendu :
    - catégorie métier ;
    - priorité ;
    - synthèse courte ;
    - première réponse proposée ;
    - risques ou incertitudes ;
    - justification.
    """;

    try
    {
        // RunAsync<T> retourne un AgentResponse<T>.
        // Il ne faut donc pas supposer que la valeur typée est retournée directement.
        var response = await agent.RunAsync<SupportTriageResult>(
            prompt,
            serializerOptions: new JsonSerializerOptions(JsonSerializerDefaults.Web));

        var result = response.Result;

        Console.WriteLine($"Catégorie : {result.Category}");
        Console.WriteLine($"Priorité  : {result.Priority}");
        Console.WriteLine($"Synthèse  : {result.Summary}");
        Console.WriteLine();
        Console.WriteLine("Réponse proposée :");
        Console.WriteLine(result.ProposedAnswer);
        Console.WriteLine();
        Console.WriteLine("Risques ou incertitudes :");
        foreach (var risk in result.Risks)
        {
            Console.WriteLine($"- {risk}");
        }
        Console.WriteLine();
        Console.WriteLine($"Justification : {result.Justification}");
    }
    catch (Exception ex)
    {
        Console.WriteLine("La démo POC n’a pas pu obtenir une réponse structurée.");
        Console.WriteLine("Pour le tournage, vérifier que le service local est lancé et que le modèle est chargé.");
        Console.WriteLine($"Détail technique : {ex.Message}");
    }
}

static void DisplayProductionPath()
{
    Console.WriteLine("=== Version chemin production ===");
    Console.WriteLine("Le POC est utile, mais il ne prouve pas l’industrialisation.");
    Console.WriteLine();

    var items = BuildChecklist();
    foreach (var item in items)
    {
        Console.WriteLine($"[{item.Family}] {item.Decision}");
        Console.WriteLine($"  Pourquoi : {item.Why}");
        Console.WriteLine($"  Risque couvert : {item.RiskCovered}");
        Console.WriteLine();
    }
}

static void DisplayIndustrializationChecklist()
{
    Console.WriteLine("=== Checklist d’industrialisation ===");
    Console.WriteLine("Cette liste n’est pas une bureaucratie : c’est une grille de décision technique.");
    Console.WriteLine();

    foreach (var item in BuildChecklist())
    {
        Console.WriteLine($"- {item.Decision}");
    }
}

static IReadOnlyList<ProductionChecklistItem> BuildChecklist() =>
[
    new("Contrat", "Définir une sortie typée et validée", "Éviter une réponse libre impossible à exploiter", "comportement non contrôlé"),
    new("Validation", "Contrôler côté hôte les champs critiques", "Le modèle propose, le logiciel valide", "décision acceptée sans garde-fou"),
    new("Sécurité", "Séparer instructions, données et contenu utilisateur", "Réduire le risque de détournement", "prompt injection"),
    new("Droits", "Filtrer les tools selon les droits réels", "Un utilisateur ne doit voir que ses capacités", "action non autorisée"),
    new("Tests", "Conserver un jeu de cas de non-régression", "Comparer les versions avant livraison", "régression silencieuse"),
    new("Audit", "Tracer entrées, décisions, tools et validations", "Pouvoir expliquer ce qui s’est passé", "absence de preuve"),
    new("Tools", "Vérifier le résultat réel des appels d’outils", "Ne pas croire une affirmation du modèle", "résultat de tool halluciné"),
    new("Données", "Évaluer la qualité du corpus documentaire", "Le RAG ne répare pas des données mauvaises", "réponse fondée sur un corpus faible"),
    new("Contexte", "Réduire et borner le contexte utile", "Limiter coût, latence et dérive", "entrée trop volumineuse"),
    new("Prompts", "Versionner les prompts hors du code applicatif", "Rendre les changements visibles et testables", "prompt invisible ou modifié sans trace"),
    new("Résilience", "Prévoir fallback et mode dégradé", "Maintenir un service acceptable", "dépendance totale au modèle"),
    new("Routage", "Choisir le bon modèle selon tâche, coût et risque", "Ne pas surpayer les cas simples", "mauvais modèle pour la tâche"),
    new("Évaluation", "Scorer les réponses selon une grille explicite", "Faire évoluer sans tout relire à la main", "évolution non mesurée")
];

public sealed record SupportTriageResult(
    string Category,
    string Priority,
    string Summary,
    string ProposedAnswer,
    string[] Risks,
    string Justification);

public sealed record ProductionChecklistItem(
    string Family,
    string Decision,
    string Why,
    string RiskCovered);
