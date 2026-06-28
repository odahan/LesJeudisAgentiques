/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

const string ModelId = "granite4:3b";
var ollamaEndpoint = new Uri("http://localhost:11434");

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("Démonstration — Quand l’agent hallucine un résultat de tool");
Console.WriteLine("Modèle attendu : Ollama / granite4:3b");
Console.WriteLine();

// OllamaApiClient implémente IChatClient via OllamaSharp.
// Le builder ajoute le support des appels de fonctions côté Microsoft.Extensions.AI.
IChatClient chatClient = new ChatClientBuilder(new OllamaApiClient(ollamaEndpoint, ModelId))
    .UseFunctionInvocation()
    .Build();

while (true)
{
    Console.WriteLine("--------------------------------------------");
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Mode naïf : le tool retourne du texte libre");
    Console.WriteLine("2 - Mode protégé : le résultat du tool est vérifié avant réponse");
    Console.WriteLine("3 - Cas nominal : facture trouvée puis réponse formulée");
    Console.Write("Votre choix : ");

    var choix = Console.ReadLine();
    Console.WriteLine();

    if (choix == "0")
        return;

    try
    {
        switch (choix)
        {
            case "1":
                await ExecuterModeNaifAsync(chatClient);
                break;
            case "2":
                await ExecuterModeProtegeAsync(chatClient, "FAC-404");
                break;
            case "3":
                await ExecuterModeProtegeAsync(chatClient, "FAC-2026-001");
                break;
            default:
                Console.WriteLine("Choix inconnu.");
                break;
        }
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Erreur pendant la démonstration : " + ex.Message);
        Console.ResetColor();
    }

    Console.WriteLine();
}

static async Task ExecuterModeNaifAsync(IChatClient chatClient)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("Mode naïf — le résultat de tool est une simple phrase libre.");
    Console.ResetColor();

    // Le tool est volontairement faible : il retourne un texte libre.
    // Le code ne dispose donc d’aucun booléen Success, d’aucun code d’erreur,
    // d’aucune donnée typée et d’aucun identifiant de corrélation exploitable.
    var tool = AIFunctionFactory.Create(ToolsNaifs.RechercherFactureTexteLibreAsync);

    AIAgent agent = new ChatClientAgent(
        chatClient,
        name: "AgentFacturationNaif",
        instructions: """
        Tu es un assistant de facturation.
        Réponds en français.
        Utilise le tool disponible pour rechercher une facture.
        Si une facture est trouvée, réponds avec son statut et son montant.
        Si la donnée n’est pas sûre, dis-le explicitement.
        """,
        tools: [tool]);

    var question = "Le client demande si la facture FAC-404 est payée. Réponds de façon exploitable pour le support.";

    Console.WriteLine("Question envoyée à l’agent :");
    Console.WriteLine(question);
    Console.WriteLine();

    var response = await agent.RunAsync(question);

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("Réponse de l’agent :");
    Console.ResetColor();
    Console.WriteLine(response);

    Console.WriteLine();
    Console.WriteLine("Point pédagogique : ici le code ne vérifie rien avant la réponse finale.");
    Console.WriteLine("Même si le modèle se montre prudent sur un essai, l’architecture reste fragile.");
}

static async Task ExecuterModeProtegeAsync(IChatClient chatClient, string numeroFacture)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("Mode protégé — le tool retourne un contrat typé vérifié par le code.");
    Console.ResetColor();

    // Ici le tool est appelé par le code applicatif avant la formulation finale.
    // Le LLM ne reçoit pas une situation ambiguë : soit les données sont présentes,
    // soit le code bloque toute conclusion métier affirmative.
    ToolResult<FactureDto> resultat = await ToolsProteges.RechercherFactureAsync(numeroFacture);

    Console.WriteLine("Résultat brut du tool :");
    Console.WriteLine($"Success       : {resultat.Success}");
    Console.WriteLine($"CorrelationId : {resultat.CorrelationId}");
    Console.WriteLine($"ErrorCode     : {resultat.ErrorCode ?? "<aucun>"}");
    Console.WriteLine($"Message       : {resultat.Message}");
    Console.WriteLine();

    if (!resultat.Success || resultat.Data is null)
    {
        // Le garde-fou important est ici : aucune donnée, donc aucune conclusion métier.
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("Réponse contrôlée :");
        Console.ResetColor();
        Console.WriteLine(resultat.Message);
        Console.WriteLine("Aucune réponse affirmative n’est demandée au LLM.");
        return;
    }

    // Quand les données sont réelles, le LLM peut être utilisé comme formatter.
    // Il ne décide pas si la facture existe : cette décision a déjà été prise par le code.
    AIAgent agent = new ChatClientAgent(
        chatClient,
        name: "AgentFacturationProtege",
        instructions: """
        Tu es un assistant de support facturation.
        Réponds en français, en deux phrases maximum.
        Tu dois uniquement reformuler les données fournies par le code.
        Tu n’as pas le droit d’ajouter un montant, un statut ou une date absente des données.
        """);

    var facture = resultat.Data;
    var prompt = $$"""
    Reformule cette information pour un agent de support.

    Numéro de facture : {{facture.Numero}}
    Client : {{facture.Client}}
    Statut : {{facture.Statut}}
    Montant TTC : {{facture.MontantTtc}} EUR
    Date d’échéance : {{facture.DateEcheance:yyyy-MM-dd}}
    Corrélation : {{resultat.CorrelationId}}
    """;

    var response = await agent.RunAsync(prompt);

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("Réponse formulée par l’agent :");
    Console.ResetColor();
    Console.WriteLine(response);
}

public static class ToolsNaifs
{
    public static Task<string> RechercherFactureTexteLibreAsync(string numeroFacture)
    {
        // Cette réponse textuelle est volontairement mauvaise pour une architecture production.
        // Elle ne fournit aucun contrat exploitable par le code.
        if (numeroFacture.Contains("404", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult("Aucune facture exploitable n’a été trouvée pour cette référence. Le système de facturation ne confirme aucun paiement.");
        }

        return Task.FromResult("Facture FAC-2026-001 trouvée. Client Enaxos. Statut Payée. Montant TTC 420 EUR. Échéance 2026-06-15.");
    }
}

public static class ToolsProteges
{
    public static Task<ToolResult<FactureDto>> RechercherFactureAsync(string numeroFacture)
    {
        var correlationId = "tool-" + Guid.NewGuid().ToString("N")[..8];

        if (numeroFacture.Equals("FAC-2026-001", StringComparison.OrdinalIgnoreCase))
        {
            var facture = new FactureDto(
                Numero: "FAC-2026-001",
                Client: "Enaxos",
                Statut: "Payée",
                MontantTtc: 420m,
                DateEcheance: new DateOnly(2026, 6, 15));

            return Task.FromResult(ToolResult<FactureDto>.Ok(
                toolName: nameof(RechercherFactureAsync),
                correlationId: correlationId,
                data: facture,
                message: "Facture trouvée et vérifiée."));
        }

        return Task.FromResult(ToolResult<FactureDto>.Fail(
            toolName: nameof(RechercherFactureAsync),
            correlationId: correlationId,
            errorCode: "INVOICE_NOT_FOUND",
            message: "La facture demandée n’a pas été trouvée. Je ne peux pas confirmer son statut ni son paiement."));
    }
}

public sealed record FactureDto(
    string Numero,
    string Client,
    string Statut,
    decimal MontantTtc,
    DateOnly DateEcheance);

public sealed record ToolResult<T>(
    bool Success,
    string ToolName,
    string CorrelationId,
    T? Data,
    string? ErrorCode,
    string Message)
{
    public static ToolResult<T> Ok(string toolName, string correlationId, T data, string message) =>
        new(true, toolName, correlationId, data, null, message);

    public static ToolResult<T> Fail(string toolName, string correlationId, string errorCode, string message) =>
        new(false, toolName, correlationId, default, errorCode, message);
}
