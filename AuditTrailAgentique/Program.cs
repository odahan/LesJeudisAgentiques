/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.AI;
using OllamaSharp;

// ------------------------------------------------------------
// Demo : Audit trail agentique avec Microsoft Agent Framework.
// Objectif : montrer la différence entre une éxecution naive
// qui affiche une décision, et une éxecution auditee qui conserve
// une chronologie relisible dans SQLite.
// ------------------------------------------------------------

const string Model = "granite4:3b";
const string DatabasePath = "audit-trail.db";

var auditStore = new AuditTrailStore(DatabasePath);
await auditStore.InitializeAsync();

// OllamaSharp expose un client compatible IChatClient.
// MAF peut donc construire un agent à partir de cette abstraction.
IChatClient chatClient = new OllamaApiClient(new Uri("http://localhost:11434"), Model);

AIAgent agent = chatClient.AsAIAgent(
    name: "TicketDecisionAgent",
    instructions: """
    Tu es un agent de support interne.
    Tu dois analyser des tickets en français.
    Tu ne dois jamais inventer de données.
    Si une information manque, tu dois l'indiquer explicitement.
    Tu peux utiliser les outils fournis pour lire un ticket et enregistrer une décision.
    Ta réponse finale doit être structurée selon le type DecisionResult attendu.
    """);

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== Audit trail agentique ===");
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Mode naïf : decision sans trace exploitable");
    Console.WriteLine("2 - Mode audité : decision + audit trail SQLite");
    Console.WriteLine("3 - Afficher les évènements d'audit");
    Console.WriteLine("4 - Réinitialiser la base d'audit");
    Console.Write("Choix : ");

    var choice = Console.ReadLine();
    Console.WriteLine();

    switch (choice)
    {
        case "0":
            return;
        case "1":
            await RunNaiveModeAsync(agent);
            break;
        case "2":
            await RunAuditedModeAsync(agent, auditStore);
            break;
        case "3":
            await DisplayAuditEventsAsync(auditStore);
            break;
        case "4":
            await auditStore.ResetAsync();
            Console.WriteLine("Base d'audit réinitialisée.");
            break;
        default:
            Console.WriteLine("Choix invalide.");
            break;
    }
}

static async Task RunNaiveModeAsync(AIAgent agent)
{
    Console.WriteLine("--- Mode naïf ---");

    var prompt = BuildPrompt("TCK-1042", "olivier", audited: false);

    try
    {
        // RunAsync<T> demande une sortie structurée sans que le code applicatif
        // ait à faire une désérialisation JSON manuelle.
        AgentResponse<DecisionResult> response = await agent.RunAsync<DecisionResult>(prompt);
        PrintDecision(response.Result);
    }
    catch (Exception ex)
    {
        // Pour stabiliser le tournage, on évite qu'une indisponibilité locale
        // d'Ollama bloque la démonstration du pattern architectural.
        Console.WriteLine($"Exécution IA indisponible : {ex.Message}");
        Console.WriteLine("Sortie déterministe de secours pour poursuivre la démo.");
        PrintDecision(DecisionResult.CreateFallback("TCK-1042"));
    }

    Console.WriteLine();
    Console.WriteLine("Constat : une décision est visible, mais aucune chronologie métier n'est consultable.");
}

static async Task RunAuditedModeAsync(AIAgent agent, AuditTrailStore auditStore)
{
    Console.WriteLine("--- Mode audité ---");

    var auditId = Guid.NewGuid().ToString("N");
    var ticketId = "TCK-1042";
    var userId = "olivier";
    var stopwatch = Stopwatch.StartNew();

    // AsyncLocal permet aux tools de retrouver la session d'audit courante
    // sans rendre leurs signatures illisibles pour la démo.
    AuditContext.Current = new AuditExecutionContext(auditId, userId, auditStore);

    try
    {
        await auditStore.AppendAsync(auditId, userId, "RequestReceived", "Demande reçue", new
        {
            ticketId,
            operation = "analyser_et_valider_ticket"
        });

        await auditStore.AppendAsync(auditId, userId, "PolicySnapshot", "Politique de décision chargée", new
        {
            policyVersion = "support-validation-v1",
            rule = "valider uniquement si le ticket est complet, non critique et correctement justifié"
        });

        var prompt = BuildPrompt(ticketId, userId, audited: true);

        await auditStore.AppendAsync(auditId, userId, "PromptPrepared", "Prompt métier préparé", new
        {
            promptKind = "decision_ticket_support",
            promptLength = prompt.Length,
            containsRawSecret = false
        });

        var chatOptions = new ChatOptions
        {
            // Les tools sont fournis au cycle MAF. Les fonctions écrivent
            // elles-mêmes dans l'audit trail lorsqu'elles sont appelées.
            Tools =
            [
                AIFunctionFactory.Create(TicketTools.LireTicket),
                AIFunctionFactory.Create(TicketTools.EnregistrerDecision)
            ]
        };

        await auditStore.AppendAsync(auditId, userId, "ToolCatalog", "Catalogue de tools fourni à l'agent", new
        {
            tools = new[] { "LireTicket", "EnregistrerDecision" }
        });

        var options = new ChatClientAgentRunOptions(chatOptions);

        AgentResponse<DecisionResult> response = await agent.RunAsync<DecisionResult>(prompt, options: options);
        var decision = response.Result ?? DecisionResult.CreateFallback(ticketId);

        stopwatch.Stop();

        await auditStore.AppendAsync(auditId, userId, "DecisionProduced", "Decision finale produite", new
        {
            decision.TicketId,
            decision.Decision,
            decision.Confidence,
            decision.Justification,
            durationMs = stopwatch.ElapsedMilliseconds
        });

        PrintDecision(decision);
        Console.WriteLine($"Identifiant d audit : {auditId}");
    }
    catch (Exception ex)
    {
        stopwatch.Stop();

        await auditStore.AppendAsync(auditId, userId, "ExecutionFailed", "Exécution IA indisponible ou non conforme", new
        {
            error = ex.Message,
            durationMs = stopwatch.ElapsedMilliseconds,
            fallback = true
        });

        var fallback = DecisionResult.CreateFallback(ticketId);
        await auditStore.AppendAsync(auditId, userId, "DecisionProduced", "Décision de secours produite", fallback);

        Console.WriteLine($"Exécution IA indisponible : {ex.Message}");
        PrintDecision(fallback);
        Console.WriteLine($"Identifiant d'audit : {auditId}");
    }
    finally
    {
        AuditContext.Current = null;
    }
}

static async Task DisplayAuditEventsAsync(AuditTrailStore auditStore)
{
    Console.WriteLine("--- Événements d'audit ---");
    var events = await auditStore.ReadLastEventsAsync(50);

    if (events.Count == 0)
    {
        Console.WriteLine("Aucun événement enregistré.");
        return;
    }

    foreach (var item in events)
    {
        Console.WriteLine($"[{item.UtcTimestamp:HH:mm:ss.fff}] {item.AuditId[..8]} | {item.EventType} | {item.Message}");
        Console.WriteLine($"  {item.PayloadJson}");
    }
}

static string BuildPrompt(string ticketId, string userId, bool audited)
{
    var auditInstruction = audited
        ? "Utilise les outils disponibles pour lire le ticket et enregistrer la décision."
        : "Analyse le ticket à partir des informations disponibles.";

    return $$"""
    Demande utilisateur : analyser le ticket {{ticketId}} pour l'utilisateur {{userId}}.

    Contrainte :
    - répondre en français ;
    - ne pas inventer de données ;
    - produire une décision courte ;
    - fournir une justification exploitable ;
    - indiquer un niveau de confiance entre 0 et 1.

    Instruction spécifique : {{auditInstruction}}
    """;
}

static void PrintDecision(DecisionResult decision)
{
    Console.WriteLine($"Ticket       : {decision.TicketId}");
    Console.WriteLine($"Décision     : {decision.Decision}");
    Console.WriteLine($"Confiance    : {decision.Confidence:0.00}");
    Console.WriteLine($"Justification: {decision.Justification}");
}

public sealed class DecisionResult
{
    public string TicketId { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public string Justification { get; set; } = string.Empty;

    public static DecisionResult CreateFallback(string ticketId) => new()
    {
        TicketId = ticketId,
        Decision = "Validation prudente refusée",
        Confidence = 0.62,
        Justification = "Sortie de secours : la décision est volontairement conservative car l'exécution IA n'a pas pu être vérifiée."
    };
}

public sealed record AuditExecutionContext(string AuditId, string UserId, AuditTrailStore Store);

public static class AuditContext
{
    private static readonly AsyncLocal<AuditExecutionContext?> Local = new();

    public static AuditExecutionContext? Current
    {
        get => Local.Value;
        set => Local.Value = value;
    }
}

public sealed class AuditEvent
{
    public long Id { get; set; }
    public string AuditId { get; set; } = string.Empty;
    public DateTimeOffset UtcTimestamp { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
}

public sealed class AuditTrailStore(string databasePath)
{
    public async Task InitializeAsync()
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
        CREATE TABLE IF NOT EXISTS AuditEvents (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            AuditId TEXT NOT NULL,
            UtcTimestamp TEXT NOT NULL,
            UserId TEXT NOT NULL,
            EventType TEXT NOT NULL,
            Message TEXT NOT NULL,
            PayloadJson TEXT NOT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_AuditEvents_AuditId ON AuditEvents(AuditId);
        """;

        await command.ExecuteNonQueryAsync();
    }

    public async Task AppendAsync(string auditId, string userId, string eventType, string message, object payload)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
        INSERT INTO AuditEvents (AuditId, UtcTimestamp, UserId, EventType, Message, PayloadJson)
        VALUES ($auditId, $utcTimestamp, $userId, $eventType, $message, $payloadJson);
        """;

        command.Parameters.AddWithValue("$auditId", auditId);
        command.Parameters.AddWithValue("$utcTimestamp", DateTimeOffset.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$eventType", eventType);
        command.Parameters.AddWithValue("$message", message);
        command.Parameters.AddWithValue("$payloadJson", JsonSerializer.Serialize(payload, JsonSerializerOptions.Web));

        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<AuditEvent>> ReadLastEventsAsync(int count)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
        SELECT Id, AuditId, UtcTimestamp, UserId, EventType, Message, PayloadJson
        FROM AuditEvents
        ORDER BY Id DESC
        LIMIT $count;
        """;
        command.Parameters.AddWithValue("$count", count);

        var result = new List<AuditEvent>();
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(new AuditEvent
            {
                Id = reader.GetInt64(0),
                AuditId = reader.GetString(1),
                UtcTimestamp = DateTimeOffset.Parse(reader.GetString(2)),
                UserId = reader.GetString(3),
                EventType = reader.GetString(4),
                Message = reader.GetString(5),
                PayloadJson = reader.GetString(6)
            });
        }

        result.Reverse();
        return result;
    }

    public async Task ResetAsync()
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync();
        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM AuditEvents;";
        await command.ExecuteNonQueryAsync();
    }

    private SqliteConnection CreateConnection() => new($"Data Source={databasePath}");
}

public static class TicketTools
{
    [Description("Lit les informations synthétiques d'un ticket de support.")]
    public static async Task<string> LireTicket(
        [Description("Identifiant du ticket à lire, par exemple TCK-1042.")] string ticketId)
    {
        var context = AuditContext.Current;
        if (context is not null)
        {
            await context.Store.AppendAsync(context.AuditId, context.UserId, "ToolCalled", "Tool LireTicket appele", new
            {
                ticketId
            });
        }

        // Le contenu est volontairement deterministic pour eviter qu une demo
        // de tournage depende d un systeme externe.
        var result = ticketId switch
        {
            "TCK-1042" => "Ticket TCK-1042 : demande de remboursement standard, client authentifié, pièce justificative présente, aucun indicateur de fraude.",
            _ => $"Ticket {ticketId} : ticket inconnu dans la base de démonstration."
        };

        if (context is not null)
        {
            await context.Store.AppendAsync(context.AuditId, context.UserId, "ToolResult", "Resultat du tool LireTicket", new
            {
                ticketId,
                summary = result
            });
        }

        return result;
    }

    [Description("Enregistre une décision de validation ou de refus pour un ticket de support.")]
    public static async Task<string> EnregistrerDecision(
        [Description("Identifiant du ticket concerné.")] string ticketId,
        [Description("Décision finale : validation, refus ou escalade.")] string decision,
        [Description("Justification courte et exploitable.")] string justification)
    {
        var context = AuditContext.Current;
        if (context is not null)
        {
            await context.Store.AppendAsync(context.AuditId, context.UserId, "ToolCalled", "Tool EnregistrerDecision appele", new
            {
                ticketId,
                decision,
                justification
            });
        }

        // Dans une vraie application, ce tool ecrirait dans le SI metier.
        // Dans la demo, on retourne simplement un accuse de reception.
        return $"Decision enregistree pour {ticketId} : {decision}.";
    }
}
