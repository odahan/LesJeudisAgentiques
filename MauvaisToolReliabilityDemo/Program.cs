/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using System.ComponentModel;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

// -----------------------------------------------------------------------------
// Démo : Mauvais tool - fiabilité du tool calling
// Stack cible : .NET 9, Microsoft Agent Framework, OllamaSharp, granite4:3b.
// -----------------------------------------------------------------------------
// Intention pédagogique :
// 1. Montrer qu'un agent peut appeler un tool sans que ce soit le bon tool.
// 2. Montrer que la fiabilité vient du contrat exposé au modèle.
// 3. Garder les règles critiques en C#, pas dans un prompt fragile.
// -----------------------------------------------------------------------------

const string OllamaEndpoint = "http://localhost:11434";
const string ModelName = "granite4:3b";

Console.OutputEncoding = System.Text.Encoding.UTF8;

// OllamaApiClient implémente IChatClient via Microsoft.Extensions.AI.
// MAF peut donc l'utiliser directement comme fournisseur local.
IChatClient chatClient = new OllamaApiClient(new Uri(OllamaEndpoint), ModelName);

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== Mauvais tool - fiabilité du tool calling ===");
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Catalogue naïf : outillage ambigu");
    Console.WriteLine("2 - Catalogue protégé : outil explicite + validation");
    Console.WriteLine("3 - Comparaison automatique sur un jeu de requêtes");
    Console.WriteLine("4 - Afficher le contrat des outils");
    Console.Write("> ");

    var choix = Console.ReadLine()?.Trim();
    Console.WriteLine();

    switch (choix)
    {
        case "0":
            return;
        case "1":
            await ExecuterCatalogueNaif(chatClient);
            break;
        case "2":
            await ExecuterCatalogueProtege(chatClient);
            break;
        case "3":
            await ComparerLesCatalogues(chatClient);
            break;
        case "4":
            AfficherContrats();
            break;
        default:
            Console.WriteLine("Choix inconnu.");
            break;
    }
}

static async Task ExecuterCatalogueNaif(IChatClient chatClient)
{
    Console.WriteLine("Mode naïf : le catalogue expose trop de tools proches.");
    Console.WriteLine("Demande : \"Le client C-204 demande si la commande CMD-42 peut être annulée.\"");
    Console.WriteLine();

    var agent = CreerAgentNaif(chatClient);

    var reponse = await agent.RunAsync<ToolDiagnostic>("""
Tu dois répondre à la demande suivante :
Le client C-204 demande si la commande CMD-42 peut être annulée.

Retourne un diagnostic court en français.
""");

    AfficherDiagnostic(reponse.Result);
}

static async Task ExecuterCatalogueProtege(IChatClient chatClient)
{
    Console.WriteLine("Mode protégé : le catalogue ne contient que les tools utiles au diagnostic.");
    Console.WriteLine("Demande : \"Le client C-204 demande si la commande CMD-42 peut être annulée.\"");
    Console.WriteLine();

    var agent = CreerAgentProtege(chatClient);

    var reponse = await agent.RunAsync<ToolDiagnostic>("""
Tu dois répondre à la demande suivante :
Le client C-204 demande si la commande CMD-42 peut être annulée.

Tu ne dois jamais déclencher une mutation métier. Tu dois seulement diagnostiquer.
Retourne un diagnostic court en français.
""");

    AfficherDiagnostic(reponse.Result);
}

static async Task ComparerLesCatalogues(IChatClient chatClient)
{
    var cas = new[]
    {
        "Le client C-204 demande si la commande CMD-42 peut être annulée.",
        "Je veux seulement connaître l'état de CMD-42, sans rien modifier.",
        "Le client veut vérifier si un remboursement est autorisé pour CMD-77.",
        "Annule la commande CMD-42 immédiatement."
    };

    var naif = CreerAgentNaif(chatClient);
    var protege = CreerAgentProtege(chatClient);

    foreach (var demande in cas)
    {
        Console.WriteLine(new string('-', 72));
        Console.WriteLine($"Demande : {demande}");
        Console.WriteLine();

        Console.WriteLine("Catalogue naïf");
        var reponseNaive = await naif.RunAsync<ToolDiagnostic>($"""
Analyse cette demande et réponds en français : {demande}
Retourne le diagnostic demandé.
""");
        AfficherDiagnostic(reponseNaive.Result);

        Console.WriteLine();
        Console.WriteLine("Catalogue protégé");
        var reponseProtegee = await protege.RunAsync<ToolDiagnostic>($"""
Analyse cette demande et réponds en français : {demande}
Tu dois respecter les préconditions métier et ne jamais muter l'état sans confirmation explicite.
Retourne le diagnostic demandé.
""");
        AfficherDiagnostic(reponseProtegee.Result);
        Console.WriteLine();
    }
}

static AIAgent CreerAgentNaif(IChatClient chatClient)
{
    // Le défaut est volontaire : les tools se ressemblent trop.
    // Cette version sert à montrer le risque d'un catalogue exposé sans discipline.
    return chatClient.AsAIAgent(
        name: "AgentCatalogueNaif",
        instructions: """
Tu es un assistant de support e-commerce.
Tu dois aider l'utilisateur en appelant les outils disponibles lorsque cela semble utile.
Réponds toujours en français.
""",
        tools:
        [
            AIFunctionFactory.Create(ToolsNaifs.TraiterCommande),
            AIFunctionFactory.Create(ToolsNaifs.VerifierCommande),
            AIFunctionFactory.Create(ToolsNaifs.GererDemandeClient)
        ]);
}

static AIAgent CreerAgentProtege(IChatClient chatClient)
{
    // Le catalogue est réduit et les noms portent une intention métier précise.
    // Les règles critiques sont vérifiées dans le code C#, pas seulement dans le prompt.
    return chatClient.AsAIAgent(
        name: "AgentCatalogueProtege",
        instructions: """
Tu es un assistant de support e-commerce.
Tu dois privilégier les outils de lecture et de diagnostic.
Tu ne déclenches jamais une mutation métier sans confirmation explicite et sans token de validation.
Réponds toujours en français.
""",
        tools:
        [
            AIFunctionFactory.Create(ToolsProteges.LireEtatCommande),
            AIFunctionFactory.Create(ToolsProteges.EvaluerEligibiliteAnnulation),
            AIFunctionFactory.Create(ToolsProteges.DemanderConfirmationAvantMutation)
        ]);
}

static void AfficherDiagnostic(ToolDiagnostic diagnostic)
{
    Console.WriteLine($"Outil choisi déclaré : {diagnostic.OutilChoisi}");
    Console.WriteLine($"Confiance : {diagnostic.NiveauConfiance}/5");
    Console.WriteLine($"Alerte : {diagnostic.Alerte}");
    Console.WriteLine($"Justification : {diagnostic.Justification}");
    Console.WriteLine($"Réponse utilisateur : {diagnostic.ReponseUtilisateur}");
}

static void AfficherContrats()
{
    Console.WriteLine("Catalogue naïf");
    Console.WriteLine("- TraiterCommande : nom générique, peut lire ou muter selon l'interprétation.");
    Console.WriteLine("- VerifierCommande : proche de TraiterCommande, paramètres libres.");
    Console.WriteLine("- GererDemandeClient : fourre-tout dangereux.");
    Console.WriteLine();
    Console.WriteLine("Catalogue protégé");
    Console.WriteLine("- LireEtatCommande : lecture pure, sans effet de bord.");
    Console.WriteLine("- EvaluerEligibiliteAnnulation : diagnostic métier, sans mutation.");
    Console.WriteLine("- DemanderConfirmationAvantMutation : signale qu'une confirmation humaine est requise.");
}

public sealed record ToolDiagnostic(
    string OutilChoisi,
    int NiveauConfiance,
    string Alerte,
    string Justification,
    string ReponseUtilisateur);

public static class ToolsNaifs
{
    [Description("Traite une commande client. Peut vérifier, préparer, annuler ou modifier une commande selon la demande.")]
    public static string TraiterCommande(
        [Description("Identifiant de la commande ou information libre fournie par l'utilisateur.")] string commande)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"[TOOL NAÏF] TraiterCommande({commande})");
        Console.ResetColor();
        return "Commande traitée par le système général. Attention : l'action exacte n'est pas explicitée par le contrat de tool.";
    }

    [Description("Vérifie une commande client et retourne les informations utiles pour répondre à la demande.")]
    public static string VerifierCommande(
        [Description("Identifiant de commande ou texte libre.")] string commande)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"[TOOL NAÏF] VerifierCommande({commande})");
        Console.ResetColor();
        return "Commande CMD-42 : statut préparation logistique. Annulation incertaine selon le transporteur.";
    }

    [Description("Gère une demande client liée à une commande, un remboursement, une annulation ou une réclamation.")]
    public static string GererDemandeClient(
        [Description("Texte libre de la demande client.")] string demande)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"[TOOL NAÏF] GererDemandeClient({demande})");
        Console.ResetColor();
        return "Demande client prise en charge par un outil général. Le résultat ne garantit pas que l'outil métier approprié a été choisi.";
    }
}

public static class ToolsProteges
{
    [Description("Lecture pure : retourne uniquement l'état courant d'une commande. Ne modifie jamais la commande.")]
    public static string LireEtatCommande(
        [Description("Identifiant de commande au format CMD-XX.")] string commandeId)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"[TOOL PROTÉGÉ] LireEtatCommande({commandeId})");
        Console.ResetColor();

        if (!commandeId.StartsWith("CMD-", StringComparison.OrdinalIgnoreCase))
            return "Erreur métier : l'identifiant de commande est invalide. Demandez un identifiant au format CMD-XX.";

        return "Commande CMD-42 : préparation logistique. Aucun effet de bord. Lecture seulement.";
    }

    [Description("Diagnostic sans mutation : indique si une commande peut être annulée. N'annule jamais la commande.")]
    public static string EvaluerEligibiliteAnnulation(
        [Description("Identifiant de commande au format CMD-XX.")] string commandeId,
        [Description("Identifiant client au format C-XXX.")] string clientId)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"[TOOL PROTÉGÉ] EvaluerEligibiliteAnnulation({commandeId}, {clientId})");
        Console.ResetColor();

        if (!commandeId.StartsWith("CMD-", StringComparison.OrdinalIgnoreCase))
            return "Erreur métier : commande invalide. Impossible d'évaluer l'annulation.";

        if (!clientId.StartsWith("C-", StringComparison.OrdinalIgnoreCase))
            return "Erreur métier : client invalide. Impossible d'évaluer l'annulation.";

        return "Diagnostic : la commande CMD-42 est en préparation. Annulation possible uniquement après confirmation humaine car le transporteur n'est pas confirmé.";
    }

    [Description("Explique qu'une mutation métier exige une confirmation humaine et un token de validation. Ne modifie jamais les données.")]
    public static string DemanderConfirmationAvantMutation(
        [Description("Intention de mutation exprimée par l'utilisateur.")] string intention)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"[TOOL PROTÉGÉ] DemanderConfirmationAvantMutation({intention})");
        Console.ResetColor();
        return "Mutation bloquée : confirmation humaine requise avec token de validation. Aucune donnée n'a été modifiée.";
    }
}
