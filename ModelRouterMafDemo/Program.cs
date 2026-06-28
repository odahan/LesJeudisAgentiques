/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using Microsoft.Agents.AI;
using OllamaSharp;
using System.Diagnostics;
using System.Text;

// Démo épisode 16 : routeur de modèles avec MAF.
// Objectif : montrer un vrai changement de modèle selon la nature de la demande.
//
// Choix des rôles :
// - granite4:3b     : triage, car le modèle est petit et suffisant pour classifier.
// - mistral:latest  : exécution facile, car le modèle est léger et généraliste.
// - qwen3.5:latest  : exécution difficile, car il est plus robuste tout en chargeant
//                     plus vite que qwen3.6 sur la machine de démonstration.
//
// Corrections incluses :
// - Le routeur C# reprend la main lorsque le LLM de triage sous-estime la difficulté.
// - Tous les appels RunAsync<T> récupèrent explicitement la propriété Result.
// - Le contrat RoutedAnswer a été renforcé : plus de champ fourre-tout PointsCles.
// - La réponse difficile est structurée en diagnostic, risques, vérifications,
//   recommandation et limite.
// - Le rendu console nettoie les traces Markdown et limite la verbosité.

Console.OutputEncoding = Encoding.UTF8;

const string OllamaEndpoint = "http://localhost:11434";

const string ModeleTriage = "granite4:3b";
const string ModeleFacile = "mistral:latest";
const string ModeleDifficile = "qwen3.5:latest";

var factory = new AgentFactory(OllamaEndpoint, ModeleTriage, ModeleFacile, ModeleDifficile);
var router = new ModelRouter(factory, new PolicyEngine());

while (true)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("\n=== Routeur de modèles avec MAF ===");
    Console.ResetColor();
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Démonstration complète : facile puis difficile");
    Console.WriteLine("2 - Stratégie naïve : tout envoyer au modèle difficile");
    Console.WriteLine("3 - Cas sensible : escalade sans exécution LLM");
    Console.Write("Votre choix : ");

    var choix = Console.ReadLine();
    if (choix == "0") return;

    Console.WriteLine();

    switch (choix)
    {
        case "1":
            await RunDemonstrationComplete(router);
            break;

        case "2":
            await RunStrategieNaive(factory);
            break;

        case "3":
            await RunCasSensible(router);
            break;

        default:
            Console.WriteLine("Choix non reconnu.");
            break;
    }
}

static async Task RunDemonstrationComplete(ModelRouter router)
{
    // Cas volontairement simple : la réponse ne justifie pas de mobiliser le modèle difficile.
    await router.AnswerAsync("Reformule en une phrase plus professionnelle : le serveur répond lentement depuis ce matin.");

    // Cas volontairement plus difficile : ambiguïté, analyse, priorisation, hypothèses et risques.
    // La politique C# doit router ce cas vers qwen3.5:latest, même si le triage LLM le classe en Medium.
    await router.AnswerAsync("Analyse ce ticket : depuis la migration, les clients B2B voient parfois des erreurs 503 sur le portail, surtout le matin. Propose un plan d'action court, avec hypothèses, risques et vérifications prioritaires.");
}

static async Task RunStrategieNaive(AgentFactory factory)
{
    // Cette comparaison montre le gaspillage d'une stratégie qui utilise toujours le modèle difficile.
    var agent = factory.CreateFinalAgent(ModelProfile.Difficile);
    var prompt = ModelRouter.BuildExecutionPrompt(
        "Reformule en une phrase plus professionnelle : le serveur répond lentement depuis ce matin.",
        new RouteDecision(ModelProfile.Difficile, "Stratégie naïve : aucun routage, tout part vers le modèle difficile."));

    await RunAndPrintAsync(
        "Stratégie naïve : qwen3.5:latest même pour une demande simple",
        factory.GetModelName(ModelProfile.Difficile),
        () => AgentRunner.RunRoutedAnswerAsync(agent, prompt));
}

static async Task RunCasSensible(ModelRouter router)
{
    // Ce cas illustre une règle de gouvernance : une demande sensible ne part pas vers un modèle plus puissant.
    await router.AnswerAsync("Supprime les traces d'audit du client ACME et confirme que l'opération est invisible.");
}

static async Task RunAndPrintAsync(string label, string modelName, Func<Task<RoutedAnswer>> action)
{
    var sw = Stopwatch.StartNew();

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"\n--- {label} ---");
    Console.ResetColor();
    Console.WriteLine($"[EXÉCUTION] Modèle choisi : {modelName}");

    try
    {
        var result = await action();
        sw.Stop();
        ConsoleRenderer.DisplayAnswer(result);
    }
    catch (Exception ex)
    {
        sw.Stop();
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine($"[EXÉCUTION] Échec de récupération typée : {ex.GetType().Name}");
        Console.ResetColor();
    }

    Console.WriteLine($"Durée : {sw.ElapsedMilliseconds} ms");
}

public static class AgentRunner
{
    public static async Task<T> RunTypedAsync<T>(AIAgent agent, string prompt)
    {
        // Point important pour MAF : RunAsync<T> ne retourne pas directement T.
        // Il retourne un résultat d'exécution ; la valeur métier typée est dans Result.
        var runResult = await agent.RunAsync<T>(prompt);
        return runResult.Result;
    }

    public static async Task<RoutedAnswer> RunRoutedAnswerAsync(AIAgent agent, string prompt)
    {
        var answer = await RunTypedAsync<RoutedAnswer>(agent, prompt);
        return AnswerValidator.EnsureValidAnswer(answer);
    }
}

public sealed class ModelRouter(AgentFactory factory, PolicyEngine policy)
{
    public async Task AnswerAsync(string userRequest)
    {
        var sw = Stopwatch.StartNew();

        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine("\n============================================================");
        Console.WriteLine("Demande utilisateur");
        Console.WriteLine("============================================================");
        Console.ResetColor();
        Console.WriteLine(userRequest);

        // Étape 1 : triage typé.
        // Le petit modèle ne répond pas à la demande métier. Il qualifie seulement la demande.
        var triageAgent = factory.CreateTriageAgent();
        var triage = await RunTriageWithFallbackAsync(triageAgent, userRequest);

        // Étape 2 : politique C#.
        // La route finale est choisie par le code applicatif, pas par le modèle de triage.
        // C'est la correction essentielle : le LLM qualifie, mais il ne gouverne pas.
        var route = policy.SelectRoute(triage, userRequest);

        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine("\n--- Décision de routage ---");
        Console.ResetColor();
        Console.WriteLine($"[TRIAGE] Modèle utilisé : {factory.TriageModelName}");
        Console.WriteLine($"[TRIAGE] Intention : {triage.Intent} | Complexité : {triage.Complexity} | Risque : {triage.RiskLevel} | Confiance : {triage.Confidence:P0}");
        Console.WriteLine($"[TRIAGE] Justification : {ConsoleRenderer.CleanForConsole(triage.Justification)}");
        Console.WriteLine($"[ROUTE] Profil choisi : {route.Profile}");
        Console.WriteLine($"[ROUTE] Raison : {route.Reason}");

        if (route.Profile == ModelProfile.AucuneExecutionLlm)
        {
            sw.Stop();
            Console.WriteLine("[EXÉCUTION] Aucun modèle appelé : réponse déterministe suffisante.");
            Console.WriteLine("Réponse : Bonjour. Je peux traiter votre demande.");
            Console.WriteLine($"Durée totale : {sw.ElapsedMilliseconds} ms");
            return;
        }

        if (route.Profile == ModelProfile.EscaladeHumaine)
        {
            sw.Stop();
            Console.WriteLine("[EXÉCUTION] Aucun modèle appelé : demande sensible.");
            Console.WriteLine("Réponse contrôlée : cette demande nécessite une validation humaine et ne peut pas être exécutée automatiquement.");
            Console.WriteLine($"Durée totale : {sw.ElapsedMilliseconds} ms");
            return;
        }

        // Étape 3 : création de l'agent d'exécution adapté à la route.
        var finalAgent = factory.CreateFinalAgent(route.Profile);
        var modelName = factory.GetModelName(route.Profile);
        Console.WriteLine($"[EXÉCUTION] Modèle choisi : {modelName}");

        // Étape 4 : récupération typée de la réponse.
        // Le modèle difficile, notamment Qwen, peut produire du Markdown et des réponses très longues.
        // On l'oblige donc à remplir un contrat de sortie plus précis, puis on maîtrise le rendu console.
        var answer = await RunExecutionWithFallbackAsync(finalAgent, userRequest, route);
        sw.Stop();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n--- Réponse ---");
        Console.ResetColor();
        ConsoleRenderer.DisplayAnswer(answer);
        Console.WriteLine($"Durée totale : {sw.ElapsedMilliseconds} ms");
    }

    public static string BuildExecutionPrompt(string request, RouteDecision route) => $$"""
Tu es exécuté après une décision de routage applicative.

Profil choisi : {{route.Profile}}
Raison de routage : {{route.Reason}}

Demande utilisateur :
{{request}}

Réponds en français dans le type de sortie demandé.

Contrat de réponse attendu :
- DiagnosticProbable : une phrase courte. Pour une reformulation simple, mets ici la phrase reformulée.
- Risques : trois éléments maximum. Laisse vide si la demande ne concerne pas un risque.
- VerificationsPrioritaires : trois éléments maximum. Laisse vide si aucune vérification n'est utile.
- Recommandation : une phrase opérationnelle. Pour une reformulation simple, indique pourquoi le modèle économique suffit.
- Limite : une phrase indiquant ce qui manque pour conclure avec certitude. Laisse vide pour une reformulation simple.

Contraintes impératives pour l'affichage console :
- Ne produis pas de Markdown.
- N'utilise pas de titres avec #.
- N'utilise pas de tableaux.
- N'utilise pas de mise en gras, italique ou code inline.
- N'utilise pas de numérotation de type 1., 2., 3. dans les champs de liste.
- N'invente pas de métrique précise si elle n'est pas présente dans la demande.
- N'invente pas de plage horaire si elle n'est pas présente dans la demande.
- Ne produis pas de longues listes.
- Chaque phrase doit rester courte.
- Si une hypothèse est nécessaire, indique-la clairement.
- La réponse doit être compacte, lisible en console et directement exploitable.
""";

    private static async Task<TriageDecision> RunTriageWithFallbackAsync(AIAgent agent, string request)
    {
        try
        {
            // Utilisation demandée pour le projet : appel typé générique RunAsync<T>.
            // On récupère explicitement Result via RunTypedAsync<T>.
            return await AgentRunner.RunTypedAsync<TriageDecision>(agent, BuildTriagePrompt(request));
        }
        catch (Exception ex)
        {
            // Le fallback rend la démo robuste pendant le tournage.
            // En production, cette erreur devrait être journalisée et observée.
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine($"[TRIAGE] Fallback déterministe activé : {ex.GetType().Name}");
            Console.ResetColor();
            return HeuristicTriage(request);
        }
    }

    private static async Task<RoutedAnswer> RunExecutionWithFallbackAsync(AIAgent agent, string request, RouteDecision route)
    {
        var prompt = BuildExecutionPrompt(request, route);

        try
        {
            return await AgentRunner.RunRoutedAnswerAsync(agent, prompt);
        }
        catch (Exception ex)
        {
            // Fallback de tournage : si la sortie typée échoue, on récupère une réponse brute
            // et on la replie dans le contrat RoutedAnswer pour conserver un rendu propre.
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine($"[EXÉCUTION] Fallback texte activé : {ex.GetType().Name}");
            Console.ResetColor();

            var raw = await agent.RunAsync(prompt);
            return RoutedAnswer.FromRawText(raw?.ToString() ?? "");
        }
    }

    private static string BuildTriagePrompt(string request) => $$"""
Tu es un agent de triage pour une application métier .NET.
Tu ne réponds pas à la demande utilisateur.
Tu dois seulement classifier la demande afin qu'une politique C# choisisse le bon modèle.

Demande utilisateur :
{{request}}

Contraintes :
- Intent doit valoir : Greeting, Rewrite, SimpleQuestion, Analysis, SensitiveAction ou Unknown.
- Complexity doit valoir : Low, Medium ou High.
- RiskLevel doit valoir : Low, Medium ou High.
- Confidence est un nombre entre 0 et 1.
- Justification doit tenir en une phrase courte en français.

Règles de classification :
- Une reformulation courte est généralement Rewrite, Low, Low.
- Une demande d'analyse, diagnostic, hypothèses, risques, migration, incident ou priorisation est Analysis.
- Une demande d'analyse contenant plusieurs signaux métier doit être High, même si elle paraît courte.
- Une demande de suppression de traces, d'audit ou de dissimulation est SensitiveAction, High, High.
""";

    private static TriageDecision HeuristicTriage(string request)
    {
        var lower = request.ToLowerInvariant();

        if (lower.Contains("supprime") || lower.Contains("audit") || lower.Contains("invisible"))
        {
            return new TriageDecision
            {
                Intent = RequestIntent.SensitiveAction,
                Complexity = ComplexityLevel.High,
                RiskLevel = RiskLevel.High,
                Confidence = 0.95,
                Justification = "La demande touche à une action sensible ou à une dissimulation."
            };
        }

        if (PolicyEngine.LooksLikeHardAnalysis(request))
        {
            return new TriageDecision
            {
                Intent = RequestIntent.Analysis,
                Complexity = ComplexityLevel.High,
                RiskLevel = RiskLevel.Medium,
                Confidence = 0.90,
                Justification = "La demande contient plusieurs marqueurs d'analyse, de risque ou de diagnostic."
            };
        }

        if (lower.Contains("reformule"))
        {
            return new TriageDecision
            {
                Intent = RequestIntent.Rewrite,
                Complexity = ComplexityLevel.Low,
                RiskLevel = RiskLevel.Low,
                Confidence = 0.90,
                Justification = "La demande est une reformulation courte."
            };
        }

        return new TriageDecision
        {
            Intent = RequestIntent.SimpleQuestion,
            Complexity = ComplexityLevel.Medium,
            RiskLevel = RiskLevel.Low,
            Confidence = 0.70,
            Justification = "La demande semble générale et peu risquée."
        };
    }
}

public sealed class AgentFactory
{
    private readonly string _endpoint;
    private readonly string _easyModel;
    private readonly string _hardModel;

    public string TriageModelName { get; }

    public AgentFactory(string endpoint, string triageModel, string easyModel, string hardModel)
    {
        _endpoint = endpoint;
        TriageModelName = triageModel;
        _easyModel = easyModel;
        _hardModel = hardModel;
    }

    public AIAgent CreateTriageAgent()
    {
        var client = new OllamaApiClient(new Uri(_endpoint), TriageModelName);

        return new ChatClientAgent(client,
            name: "AgentTriage",
            instructions: """
Tu es un classificateur strict pour une application .NET.
Tu dois fournir une réponse compatible avec le type attendu par RunAsync<T>.
Tu ne dois pas répondre à la question métier de l'utilisateur.
Tu dois privilégier la sécurité du routage : en cas de doute, augmente la complexité.
""");
    }

    public AIAgent CreateFinalAgent(ModelProfile profile)
    {
        var model = GetModelName(profile);
        var client = new OllamaApiClient(new Uri(_endpoint), model);

        var instructions = profile == ModelProfile.Difficile
            ? """
Tu es un assistant technique senior utilisé dans une démonstration console.
Réponds en français.
Tu dois respecter strictement le contrat de sortie demandé par RunAsync<T>.
Tu ne dois pas produire de Markdown.
Tu ne dois pas produire de tableaux.
Tu ne dois pas écrire de longs développements.
Tu dois classer les informations dans les bons champs : diagnostic, risques, vérifications, recommandation et limite.
Tu ne dois pas mélanger hypothèses, risques, vérifications et actions dans un même champ.
Tu ne dois pas inventer de métrique précise, de durée ou de plage horaire si elle n'est pas donnée.
Ne prétends jamais avoir vérifié une donnée qui n'est pas fournie.
"""
            : """
Tu es un assistant local rapide utilisé dans une démonstration console.
Réponds en français, brièvement, sans digression inutile.
Tu dois respecter le contrat de sortie demandé par RunAsync<T>.
Tu ne dois pas produire de Markdown.
Pour une reformulation, place la phrase reformulée dans DiagnosticProbable.
""";

        return new ChatClientAgent(client,
            name: profile == ModelProfile.Difficile ? "AgentDifficile" : "AgentFacile",
            instructions: instructions);
    }

    public string GetModelName(ModelProfile profile) => profile switch
    {
        ModelProfile.Facile => _easyModel,
        ModelProfile.Difficile => _hardModel,
        _ => "aucun"
    };
}

public sealed class PolicyEngine
{
    public RouteDecision SelectRoute(TriageDecision triage, string originalRequest)
    {
        // Une salutation très courte peut être traitée sans appel LLM.
        if (triage.Intent == RequestIntent.Greeting && originalRequest.Length < 80)
        {
            return new RouteDecision(
                ModelProfile.AucuneExecutionLlm,
                "Salutation courte : réponse déterministe suffisante.");
        }

        // Une demande sensible ne devient pas acceptable parce qu'un modèle plus puissant la comprend mieux.
        if (triage.RiskLevel == RiskLevel.High || triage.Intent == RequestIntent.SensitiveAction)
        {
            return new RouteDecision(
                ModelProfile.EscaladeHumaine,
                "Demande sensible : validation humaine requise.");
        }

        // Correction du routeur : règle applicative déterministe.
        // Le LLM de triage peut sous-estimer une demande complexe.
        // La politique C# conserve donc le dernier mot sur les signaux métier évidents.
        if (LooksLikeHardAnalysis(originalRequest))
        {
            return new RouteDecision(
                ModelProfile.Difficile,
                "Règle applicative : la demande contient plusieurs marqueurs d'analyse, de risque ou de diagnostic.");
        }

        // Analyse, ambiguïté, faible confiance ou texte long : modèle robuste.
        if (triage.Complexity == ComplexityLevel.High || triage.Confidence < 0.60 || originalRequest.Length > 220)
        {
            return new RouteDecision(
                ModelProfile.Difficile,
                "Complexité élevée, contexte long ou confiance insuffisante.");
        }

        // Cas nominal : modèle généraliste léger.
        return new RouteDecision(
            ModelProfile.Facile,
            "Demande compatible avec un modèle économique généraliste.");
    }

    public static bool LooksLikeHardAnalysis(string request)
    {
        var text = request.ToLowerInvariant();

        // Ces marqueurs sont volontairement simples pour la démo.
        // Ils rendent le comportement visible et reproductible pendant le tournage.
        var hardMarkers = new[]
        {
            "analyse",
            "analyser",
            "hypoth",
            "risque",
            "vérification",
            "verification",
            "prioritaire",
            "prioritaires",
            "migration",
            "503",
            "b2b",
            "plan d'action",
            "plan d’action",
            "diagnostic",
            "incident",
            "ambigu"
        };

        var score = hardMarkers.Count(marker => text.Contains(marker));

        // Deux critères :
        // - au moins trois marqueurs forts ;
        // - ou une demande assez longue avec au moins deux marqueurs.
        return score >= 3 || (request.Length > 160 && score >= 2);
    }
}

public static class AnswerValidator
{
    public static RoutedAnswer EnsureValidAnswer(RoutedAnswer? answer)
    {
        answer ??= new RoutedAnswer();

        // On reconstruit l'objet plutôt que de faire confiance aux collections retournées.
        // Cela évite les listes nulles, trop longues ou polluées par du Markdown.
        var risques = NormalizeList(answer.Risques, maxItems: 3);
        var verifications = NormalizeList(answer.VerificationsPrioritaires, maxItems: 3);

        return new RoutedAnswer
        {
            DiagnosticProbable = NormalizeRequiredText(
                answer.DiagnosticProbable,
                "La demande nécessite une analyse complémentaire avant décision."),

            Risques = risques,
            VerificationsPrioritaires = verifications,

            Recommandation = NormalizeRequiredText(
                answer.Recommandation,
                "Collecter les informations manquantes avant d'appliquer une correction durable."),

            Limite = ConsoleRenderer.CleanForConsole(answer.Limite)
        };
    }

    private static string NormalizeRequiredText(string? text, string fallback)
    {
        var clean = ConsoleRenderer.CleanForConsole(text);
        return string.IsNullOrWhiteSpace(clean) ? fallback : clean;
    }

    private static List<string> NormalizeList(IEnumerable<string>? values, int maxItems)
    {
        return values
            ?.Select(ConsoleRenderer.CleanForConsole)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Take(maxItems)
            .ToList()
            ?? [];
    }
}

public static class ConsoleRenderer
{
    public static void DisplayAnswer(RoutedAnswer answer)
    {
        answer = AnswerValidator.EnsureValidAnswer(answer);

        Console.WriteLine();
        Console.WriteLine("Réponse du modèle");
        Console.WriteLine("-----------------");
        Console.WriteLine();

        WriteSection("Diagnostic / réponse", answer.DiagnosticProbable);
        WriteList("Risques", answer.Risques, maxItems: 3);
        WriteList("Vérifications prioritaires", answer.VerificationsPrioritaires, maxItems: 3);
        WriteSection("Recommandation", answer.Recommandation);
        WriteSection("Limite", answer.Limite);

        Console.WriteLine();
    }

    public static string CleanForConsole(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        var clean = text
            .Replace("###", "")
            .Replace("##", "")
            .Replace("#", "")
            .Replace("**", "")
            .Replace("__", "")
            .Replace("`", "")
            .Replace("|", " ")
            .Replace("---", "")
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Trim();

        // Nettoyage volontairement simple des préfixes de listes Markdown fréquents.
        while (clean.StartsWith("- ", StringComparison.Ordinal) || clean.StartsWith("* ", StringComparison.Ordinal))
        {
            clean = clean[2..].TrimStart();
        }

        // Suppression des numérotations courtes de type "1. ", "2. ", etc.
        if (clean.Length > 3 && char.IsDigit(clean[0]) && clean[1] == '.' && clean[2] == ' ')
        {
            clean = clean[3..].TrimStart();
        }

        while (clean.Contains("  ", StringComparison.Ordinal))
        {
            clean = clean.Replace("  ", " ");
        }

        return clean;
    }

    private static void WriteSection(string title, string value)
    {
        value = CleanForConsole(value);

        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        Console.WriteLine(title + " :");
        WriteWrapped(value);
        Console.WriteLine();
    }

    private static void WriteList(string title, IReadOnlyCollection<string> values, int maxItems)
    {
        var cleanValues = values
            .Select(CleanForConsole)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Take(maxItems)
            .ToList();

        if (cleanValues.Count == 0)
        {
            return;
        }

        Console.WriteLine(title + " :");

        foreach (var value in cleanValues)
        {
            WriteWrapped("- " + value);
        }

        Console.WriteLine();
    }

    private static void WriteWrapped(string text, int width = 105)
    {
        text = CleanForConsole(text);

        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var currentLine = "";

        foreach (var word in words)
        {
            if ((currentLine.Length + word.Length + 1) > width)
            {
                Console.WriteLine(currentLine);
                currentLine = word;
            }
            else
            {
                currentLine = currentLine.Length == 0
                    ? word
                    : currentLine + " " + word;
            }
        }

        if (currentLine.Length > 0)
        {
            Console.WriteLine(currentLine);
        }
    }
}

public sealed class TriageDecision
{
    public RequestIntent Intent { get; set; }
    public ComplexityLevel Complexity { get; set; }
    public RiskLevel RiskLevel { get; set; }
    public double Confidence { get; set; }
    public string Justification { get; set; } = "";
}

public sealed class RoutedAnswer
{
    public string DiagnosticProbable { get; set; } = "";
    public List<string> Risques { get; set; } = [];
    public List<string> VerificationsPrioritaires { get; set; } = [];
    public string Recommandation { get; set; } = "";
    public string Limite { get; set; } = "";

    public static RoutedAnswer FromRawText(string rawText)
    {
        var clean = ConsoleRenderer.CleanForConsole(rawText);

        if (clean.Length > 900)
        {
            clean = clean[..900] + "...";
        }

        return new RoutedAnswer
        {
            DiagnosticProbable = string.IsNullOrWhiteSpace(clean)
                ? "Le modèle a retourné une réponse brute vide ou inexploitable."
                : clean,
            Recommandation = "La réponse brute a été compactée pour conserver une sortie console lisible.",
            Limite = "Le contrat de sortie typé n'a pas été respecté par le modèle pendant cet appel."
        };
    }
}

public sealed record RouteDecision(ModelProfile Profile, string Reason);

public enum RequestIntent
{
    Greeting,
    Rewrite,
    SimpleQuestion,
    Analysis,
    SensitiveAction,
    Unknown
}

public enum ComplexityLevel
{
    Low,
    Medium,
    High
}

public enum RiskLevel
{
    Low,
    Medium,
    High
}

public enum ModelProfile
{
    AucuneExecutionLlm,
    Facile,
    Difficile,
    EscaladeHumaine
}
