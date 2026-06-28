/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OllamaSharp;

// Démo volontairement courte : l'objectif n'est pas de couvrir toute la configuration .NET,
// mais de montrer la différence entre un prompt caché dans le code et un profil chargé proprement.

using IHost host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        // On lie les sections appsettings.json à des options typées.
        // Il n'y a pas de désérialisation JSON manuelle dans le code applicatif.
        services.Configure<LlmOptions>(context.Configuration.GetSection("Llm"));
        services.Configure<PromptCatalogOptions>(context.Configuration.GetSection("PromptCatalog"));

        services.AddSingleton<PromptProfileProvider>();
        services.AddSingleton<TriageAgentFactory>();

        // Le client de chat est enregistré derrière l'abstraction IChatClient.
        // Ici, la démo utilise OllamaSharp et le modèle configuré dans appsettings.json.
        services.AddSingleton<IChatClient>(serviceProvider =>
        {
            LlmOptions options = serviceProvider.GetRequiredService<IOptions<LlmOptions>>().Value;

            var ollama = new OllamaApiClient(new Uri(options.Endpoint))
            {
                SelectedModel = options.Model
            };

            return ollama;
        });
    })
    .Build();

var factory = host.Services.GetRequiredService<TriageAgentFactory>();
var profileProvider = host.Services.GetRequiredService<PromptProfileProvider>();

const string userRequest = "Le client indique que la facturation est bloquée depuis ce matin pour trois comptes importants. Il demande une action rapide, mais il n'y a pas encore de message d'erreur précis.";

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== Prompts en production ===");
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Agent avec prompt en dur");
    Console.WriteLine("2 - Agent avec prompt chargé depuis configuration");
    Console.WriteLine("3 - Choisir le profil de prompt configuré");
    Console.WriteLine("4 - Afficher le profil de prompt courant");
    Console.Write("Choix : ");

    string? choice = Console.ReadLine();
    Console.WriteLine();

    switch (choice)
    {
        case "0":
            return;

        case "1":
            await RunAgentAsync(factory.CreateHardcodedAgent(), "prompt-en-dur", userRequest);
            break;

        case "2":
            PromptProfile currentProfile = profileProvider.GetCurrentProfile();
            Console.WriteLine($"Profil chargé : {currentProfile.Id} / version {currentProfile.Version}");
            await RunAgentAsync(factory.CreateConfiguredAgent(currentProfile), currentProfile.Id, userRequest);
            break;

        case "3":
            SelectPromptProfile(profileProvider);
            break;

        case "4":
            PrintProfile(profileProvider.GetCurrentProfile(), "Profil courant");
            break;

        default:
            Console.WriteLine("Choix non reconnu.");
            break;
    }
}

static async Task RunAgentAsync(ChatClientAgent agent, string promptProfileId, string request)
{
    Console.WriteLine($"Profil d'instructions : {promptProfileId}");
    Console.WriteLine("Demande envoyée à l'agent :");
    Console.WriteLine(request);
    Console.WriteLine();

    // RunAsync<T> demande une sortie structurée. Le framework se charge de produire
    // le schéma attendu et de matérialiser la réponse dans le type TriageResult.
    AgentResponse<TriageResult> response = await agent.RunAsync<TriageResult>(
        request,
        session: null,
        serializerOptions: JsonSerializerOptions.Web,
        options: null);

    TriageResult result = response.Result;

    Console.WriteLine("Résultat structuré :");
    Console.WriteLine($"Catégorie    : {result.Category}");
    Console.WriteLine($"Priorité     : {result.Priority}");
    Console.WriteLine($"Justification: {result.Justification}");
    Console.WriteLine($"Action       : {result.RecommendedAction}");
}

static void SelectPromptProfile(PromptProfileProvider profileProvider)
{
    IReadOnlyList<PromptProfile> profiles = profileProvider.GetAvailableProfiles();
    PromptProfile currentProfile = profileProvider.GetCurrentProfile();

    Console.WriteLine("Profils disponibles :");

    for (int index = 0; index < profiles.Count; index++)
    {
        PromptProfile profile = profiles[index];
        string marker = profile.Id.Equals(currentProfile.Id, StringComparison.OrdinalIgnoreCase) ? "*" : " ";
        Console.WriteLine($"{index + 1} - [{marker}] {profile.Id} / version {profile.Version} - {profile.Purpose}");
    }

    Console.WriteLine();
    Console.Write("Numéro ou identifiant du profil à utiliser : ");
    string? selectedValue = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(selectedValue))
    {
        Console.WriteLine("Aucun profil sélectionné.");
        return;
    }

    PromptProfile? selectedProfile = null;

    // Pendant le tournage, choisir par numéro est plus rapide et évite les fautes de frappe.
    if (int.TryParse(selectedValue, out int selectedIndex)
        && selectedIndex >= 1
        && selectedIndex <= profiles.Count)
    {
        selectedProfile = profiles[selectedIndex - 1];
    }
    else
    {
        // Le choix par identifiant reste utile pour montrer que le profil est nommé.
        selectedProfile = profiles.FirstOrDefault(profile =>
            profile.Id.Equals(selectedValue, StringComparison.OrdinalIgnoreCase));
    }

    if (selectedProfile is null)
    {
        Console.WriteLine("Profil introuvable.");
        return;
    }

    profileProvider.SelectCurrentProfile(selectedProfile.Id);
    Console.WriteLine($"Profil courant : {selectedProfile.Id} / version {selectedProfile.Version}");
}

static void PrintProfile(PromptProfile profile, string title)
{
    Console.WriteLine(title);
    Console.WriteLine($"Id           : {profile.Id}");
    Console.WriteLine($"Version      : {profile.Version}");
    Console.WriteLine($"Agent        : {profile.AgentName}");
    Console.WriteLine($"Modèle cible : {profile.ModelProfile}");
    Console.WriteLine($"Intention    : {profile.Purpose}");
    Console.WriteLine();
    Console.WriteLine("Instructions chargées :");
    Console.WriteLine(profile.Instructions);
}

public sealed class TriageAgentFactory(IChatClient chatClient, PromptProfileProvider profileProvider)
{
    // Variante volontairement naïve : le prompt est caché dans le code.
    // Pour modifier ce comportement, il faut modifier, recompiler et redéployer.
    private const string HardcodedInstructions = """
        Tu es un agent de triage support. Réponds en français.
        Classe le ticket dans une catégorie courte, donne une priorité et propose une action.
        Sois prudent si les informations sont incomplètes.
        """;

    public ChatClientAgent CreateHardcodedAgent()
    {
        return new ChatClientAgent(
            chatClient,
            instructions: HardcodedInstructions,
            name: "AgentTriagePromptEnDur",
            description: "Agent de triage dont les instructions sont codées en dur.");
    }

    public ChatClientAgent CreateConfiguredAgent(PromptProfile? profile = null)
    {
        // Variante propre : la classe d'agent ne porte plus l'intention opérationnelle.
        // Elle reçoit un profil nommé, versionné et traçable.
        PromptProfile selectedProfile = profile ?? profileProvider.GetCurrentProfile();

        return new ChatClientAgent(
            chatClient,
            instructions: selectedProfile.Instructions,
            name: selectedProfile.AgentName,
            description: $"Agent de triage utilisant le profil {selectedProfile.Id} version {selectedProfile.Version}.");
    }
}

public sealed class PromptProfileProvider(IOptions<PromptCatalogOptions> options)
{
    private readonly PromptCatalogOptions _catalog = options.Value;
    private string _currentProfileId = options.Value.ActiveProfile;

    public IReadOnlyList<PromptProfile> GetAvailableProfiles()
    {
        if (_catalog.Profiles.Count == 0)
        {
            throw new InvalidOperationException("Aucun profil de prompt n'est configuré.");
        }

        return _catalog.Profiles.Values
            .OrderBy(profile => profile.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public PromptProfile GetCurrentProfile()
    {
        if (string.IsNullOrWhiteSpace(_currentProfileId))
        {
            throw new InvalidOperationException("Aucun profil courant n'est configuré.");
        }

        return GetProfile(_currentProfileId);
    }

    public PromptProfile SelectCurrentProfile(string profileId)
    {
        PromptProfile profile = GetProfile(profileId);
        _currentProfileId = profile.Id;
        return profile;
    }

    private PromptProfile GetProfile(string profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId))
        {
            throw new InvalidOperationException("L'identifiant du profil de prompt est vide.");
        }

        if (!_catalog.Profiles.TryGetValue(profileId, out PromptProfile? profile))
        {
            throw new InvalidOperationException($"Le profil '{profileId}' est introuvable dans la configuration.");
        }

        return profile;
    }
}

public sealed class LlmOptions
{
    public string Endpoint { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "granite4:3b";
}

public sealed class PromptCatalogOptions
{
    public string ActiveProfile { get; set; } = "triage-prudent";
    public Dictionary<string, PromptProfile> Profiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class PromptProfile
{
    public string Id { get; set; } = "";
    public string Version { get; set; } = "";
    public string AgentName { get; set; } = "";
    public string ModelProfile { get; set; } = "";
    public string Purpose { get; set; } = "";
    public string Instructions { get; set; } = "";
}

public sealed class TriageResult
{
    public string Category { get; set; } = "";
    public string Priority { get; set; } = "";
    public string Justification { get; set; } = "";
    public string RecommendedAction { get; set; } = "";
}
