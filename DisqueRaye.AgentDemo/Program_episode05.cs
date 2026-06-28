/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

// Démonstration corrigée pour l'épisode :
// "Agent IA : le syndrome du disque rayé".
//
// Objectif pédagogique :
// - montrer qu'un agent naïf peut répéter le même appel de tool sans information nouvelle ;
// - montrer qu'un garde-fou déterministe bloque le second appel identique ;
// - conserver un usage de Microsoft Agent Framework pour la réponse structurée finale ;
// - utiliser Ollama en local avec le modèle granite4:3b ;
// - éviter la désérialisation JSON manuelle côté application grâce à RunAsync<T>.

const string Modele = "granite4:3b";
var endpointOllama = new Uri("http://localhost:11434");

// OllamaSharp fournit le client local. Microsoft Agent Framework orchestre l'agent au-dessus du client.
IChatClient chatClient = new OllamaApiClient(endpointOllama, Modele);

AIAgent agentRedacteur = new ChatClientAgent(
    chatClient,
    name: "RedacteurFinal",
    instructions: """
Tu es un agent de synthèse intégré dans une application .NET.
Tu réponds en français.
Tu dois produire une réponse métier courte, prudente et structurée.
Tu ne dois jamais inventer une information absente des observations fournies.
""");

var optionsJson = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    WriteIndented = false
};

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== Agent IA : syndrome du disque rayé ===");
Console.WriteLine("Modèle : Ollama / granite4:3b");
Console.WriteLine();

const string numeroCommande = "CMD-42";

await ExecuterModeNaifAsync(agentRedacteur, numeroCommande, optionsJson);
Console.WriteLine();
await ExecuterModeProtegeAsync(agentRedacteur, numeroCommande, optionsJson);

static async Task ExecuterModeNaifAsync(AIAgent agentRedacteur, string numeroCommande, JsonSerializerOptions optionsJson)
{
    Console.WriteLine("--- Mode naïf : l'agent répète le même outil ---");

    var observations = new List<ObservationTool>();

    // Mauvaise politique volontaire :
    // tant que la confirmation transporteur est absente, on relance le même outil.
    // C'est précisément le défaut que la vidéo veut montrer.
    for (var iteration = 1; iteration <= 3; iteration++)
    {
        Console.WriteLine($"Itération {iteration}");

        var observation = AppelerToolRechercheStatut(numeroCommande);
        observations.Add(observation);

        Console.WriteLine($"Tool appelé : RechercherStatutCommande({numeroCommande}) => {observation.Message}");

        if (!observation.ConfirmationTransporteurDisponible)
        {
            Console.WriteLine("Décision naïve : la confirmation transporteur manque, donc l'agent relance le même outil.");
            Console.WriteLine();
        }
    }

    Console.WriteLine("Limite atteinte : l'agent a répété le même appel sans obtenir d'information nouvelle.");

    var reponse = await ProduireReponseFinaleAsync(
        agentRedacteur,
        scenario: "mode naïf avec répétition non contrôlée",
        observations,
        arretControle: false,
        raisonArret: "Le nombre maximal d'itérations de démonstration a été atteint.",
        optionsJson);

    Console.WriteLine("Réponse finale : " + reponse.MessageUtilisateur);
}

static async Task ExecuterModeProtegeAsync(AIAgent agentRedacteur, string numeroCommande, JsonSerializerOptions optionsJson)
{
    Console.WriteLine("--- Mode protégé : le garde-fou bloque le disque rayé ---");

    var gouverneur = new ToolLoopGovernor(maxIterations: 4, maxRepetitionsParSignature: 1);
    var observations = new List<ObservationTool>();

    for (var iteration = 1; iteration <= 3; iteration++)
    {
        Console.WriteLine($"Itération {iteration}");

        var signature = ToolSignature.Create("RechercherStatutCommande", numeroCommande);
        var decision = gouverneur.CanExecute(signature);

        if (!decision.Allowed)
        {
            Console.WriteLine("Arrêt contrôlé : " + decision.Reason);

            var reponseBloquee = await ProduireReponseFinaleAsync(
                agentRedacteur,
                scenario: "mode protégé avec blocage du second appel identique",
                observations,
                arretControle: true,
                raisonArret: decision.Reason,
                optionsJson);

            Console.WriteLine("Réponse finale : " + reponseBloquee.MessageUtilisateur);
            return;
        }

        var observation = AppelerToolRechercheStatut(numeroCommande);
        gouverneur.Record(signature);
        observations.Add(observation);

        Console.WriteLine($"Tool appelé : RechercherStatutCommande({numeroCommande}) => {observation.Message}");

        if (!observation.ConfirmationTransporteurDisponible)
        {
            Console.WriteLine("Décision suivante simulée : l'agent voudrait relancer le même outil.");
            Console.WriteLine();
        }
    }
}

static ObservationTool AppelerToolRechercheStatut(string numeroCommande)
{
    // Tool métier volontairement stable : à chaque appel identique, il renvoie la même information.
    // C'est indispensable pour rendre le syndrome visible : répéter l'appel ne produit aucun progrès.
    if (numeroCommande != "CMD-42")
    {
        return new ObservationTool(
            ToolName: "RechercherStatutCommande",
            Argument: numeroCommande,
            Message: "Commande inconnue.",
            ConfirmationTransporteurDisponible: false);
    }

    return new ObservationTool(
        ToolName: "RechercherStatutCommande",
        Argument: numeroCommande,
        Message: "Commande trouvée. Dernier événement : préparation logistique. Confirmation transporteur non disponible.",
        ConfirmationTransporteurDisponible: false);
}

static async Task<ReponseFinale> ProduireReponseFinaleAsync(
    AIAgent agentRedacteur,
    string scenario,
    List<ObservationTool> observations,
    bool arretControle,
    string raisonArret,
    JsonSerializerOptions optionsJson)
{
    var observationsTexte = string.Join("\n", observations.Select((o, i) =>
        $"Observation {i + 1} : tool={o.ToolName}, argument={o.Argument}, résultat={o.Message}"));

    var prompt = $$"""
Contexte de démonstration : {{scenario}}

Observations disponibles :
{{observationsTexte}}

Arrêt contrôlé : {{(arretControle ? "oui" : "non")}}
Raison de l'arrêt : {{raisonArret}}

Rédige une réponse finale courte pour l'utilisateur.
Contraintes :
- répondre en français ;
- ne pas prétendre que la confirmation transporteur est disponible ;
- si l'arrêt est contrôlé, expliquer que le même outil n'est pas relancé avec les mêmes arguments ;
- produire une réponse de type ReponseFinale.
""";

    // RunAsync<T> demande une sortie structurée directement typée.
    // On évite donc de manipuler nous-mêmes un bloc JSON ou de parser la réponse du modèle.
    var resultat = await agentRedacteur.RunAsync<ReponseFinale>(
        prompt,
        serializerOptions: optionsJson);

    return resultat.Result;
}

public sealed record ObservationTool(
    string ToolName,
    string Argument,
    string Message,
    bool ConfirmationTransporteurDisponible);

public sealed class ReponseFinale
{
    [JsonPropertyName("messageUtilisateur")]
    public string MessageUtilisateur { get; set; } = "La commande est en préparation logistique, mais la confirmation transporteur n'est pas disponible.";

    [JsonPropertyName("decisionTechnique")]
    public string DecisionTechnique { get; set; } = "Aucune information nouvelle n'a été obtenue.";
}

public sealed record ToolSignature(string ToolName, string ArgumentHash)
{
    public static ToolSignature Create(string toolName, string argument)
    {
        // Signature stable : même tool + mêmes arguments = même empreinte.
        // Dans une application réelle, il faudrait normaliser l'objet d'arguments complet.
        var normalizedArgument = argument.Trim().ToUpperInvariant();
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalizedArgument));
        var hash = Convert.ToHexString(bytes);
        return new ToolSignature(toolName.Trim(), hash);
    }
}

public sealed class ToolLoopGovernor
{
    private readonly int _maxIterations;
    private readonly int _maxRepetitionsParSignature;
    private readonly Dictionary<ToolSignature, int> _compteurs = new();
    private int _iterations;

    public ToolLoopGovernor(int maxIterations, int maxRepetitionsParSignature)
    {
        _maxIterations = maxIterations;
        _maxRepetitionsParSignature = maxRepetitionsParSignature;
    }

    public GuardDecision CanExecute(ToolSignature signature)
    {
        if (_iterations >= _maxIterations)
        {
            return new GuardDecision(false, "budget maximal d'itérations atteint");
        }

        var repetitions = _compteurs.TryGetValue(signature, out var count) ? count : 0;
        if (repetitions >= _maxRepetitionsParSignature)
        {
            return new GuardDecision(false, "appel de tool identique déjà exécuté");
        }

        return new GuardDecision(true, "appel autorisé");
    }

    public void Record(ToolSignature signature)
    {
        _iterations++;
        _compteurs[signature] = _compteurs.TryGetValue(signature, out var count) ? count + 1 : 1;
    }
}

public sealed record GuardDecision(bool Allowed, string Reason);
