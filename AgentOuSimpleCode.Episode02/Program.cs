/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

// La console est configurée en UTF-8 pour afficher correctement les accents.
// C'est important ici puisque toute la démo, les commentaires et les prompts
// sont volontairement en français.
Console.OutputEncoding = System.Text.Encoding.UTF8;

// ============================================================================
// Épisode 2 - Agent IA ou simple code ?
// ----------------------------------------------------------------------------
// Objectif de cette démonstration :
// Montrer qu'un agent IA ne doit pas être utilisé par réflexe.
//
// L'idée centrale est simple :
// - quand le besoin est fermé, stable et calculable, on écrit du code C# ;
// - quand le besoin suit plusieurs étapes connues, on utilise un workflow ;
// - quand le besoin est ouvert, ambigu ou conversationnel, l'agent IA peut
//   devenir pertinent.
//
// Ce programme est donc organisé comme une démonstration d'architecture,
// pas comme une démo "effet waouh" autour d'un LLM.
//
// Le message à faire passer dans la vidéo :
// un agent utile est un composant logiciel contrôlé. Ce n'est pas un oracle,
// ni un remplacement automatique du code métier.
// ============================================================================

const string UrlOllama = "http://localhost:11434";
const string ModeleOllama = "granite4:3b";

// Le routeur représente la décision d'architecture.
// Il ne s'appuie pas sur le LLM.
// C'est volontaire : la décision de faire appel ou non à un agent doit rester
// explicite, testable et compréhensible par l'équipe technique.
var routeur = new RouteurArchitecture();

// Le service agent encapsule l'appel à MAF et à Ollama.
// L'objectif est de montrer que l'agent est une branche possible du système,
// pas le point d'entrée obligatoire de toute la logique applicative.
var serviceAgent = new ServiceAgentArchitecture(UrlOllama, ModeleOllama);

AfficherIntroduction();

// Boucle principale de la démo.
// Le menu permet de jouer les scénarios séparément pendant les explications,
// ou de tout dérouler d'un bloc pour la captation vidéo.
while (true)
{
    AfficherMenu();
    var choix = Console.ReadLine()?.Trim();

    Console.WriteLine();

    switch (choix)
    {
        case "0":
            Console.WriteLine("Fin de la démonstration.");
            return;

        case "1":
            // Cas 1 : le piège classique.
            // Beaucoup de projets voudraient ici appeler un agent IA pour
            // "faire moderne", alors qu'une simple règle C# suffit largement.
            await ExecuterScenarioAsync(
                CatalogueDemandes.CalculRemise,
                routeur,
                serviceAgent);
            break;

        case "2":
            // Cas 2 : le traitement est un peu plus structuré.
            // Il existe plusieurs étapes, mais elles sont connues à l'avance.
            // C'est donc un bon candidat pour un workflow explicite, pas pour
            // un agent autonome.
            await ExecuterScenarioAsync(
                CatalogueDemandes.QualificationSupport,
                routeur,
                serviceAgent);
            break;

        case "3":
            // Cas 3 : le besoin devient ouvert.
            // On demande une explication, un arbitrage et une formulation.
            // Ici, l'agent IA peut apporter une valeur réelle, à condition
            // de rester encadré par l'application.
            await ExecuterScenarioAsync(
                CatalogueDemandes.ConseilArchitecture,
                routeur,
                serviceAgent);
            break;

        case "4":
            // Mode tournage.
            // Cette option permet de dérouler les trois scénarios dans l'ordre
            // logique de l'épisode :
            //   1. trop simple pour un agent ;
            //   2. structuré, mais pas agentique ;
            //   3. suffisamment ouvert pour justifier un agent contrôlé.
            await ExecuterScenarioAsync(CatalogueDemandes.CalculRemise, routeur, serviceAgent);
            await ExecuterScenarioAsync(CatalogueDemandes.QualificationSupport, routeur, serviceAgent);
            await ExecuterScenarioAsync(CatalogueDemandes.ConseilArchitecture, routeur, serviceAgent);
            break;

        default:
            Console.WriteLine("Choix non reconnu. Utilisez 0, 1, 2, 3 ou 4.");
            break;
    }

    Console.WriteLine();
    Console.WriteLine("Appuyez sur Entrée pour revenir au menu...");
    Console.ReadLine();
}

static void AfficherIntroduction()
{
    Console.Clear();
    Console.WriteLine("Épisode 2 - Agent IA ou simple code ?");
    Console.WriteLine("Démo CLI .NET 9 + Microsoft Agent Framework + Ollama local");
    Console.WriteLine("Modèle attendu : granite4:3b");
    Console.WriteLine(new string('-', 78));
    Console.WriteLine("But : choisir le bon niveau d'abstraction avant d'appeler un agent IA.");
    Console.WriteLine();
}

static void AfficherMenu()
{
    Console.WriteLine(new string('-', 78));
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Cas simple : fonction C# déterministe");
    Console.WriteLine("2 - Cas structuré : workflow explicite");
    Console.WriteLine("3 - Cas ouvert : agent IA avec MAF et Ollama");
    Console.WriteLine("4 - Dérouler les trois cas pour la vidéo");
    Console.Write("Votre choix : ");
}

static async Task ExecuterScenarioAsync(
    DemandeMetier demande,
    RouteurArchitecture routeur,
    ServiceAgentArchitecture serviceAgent)
{
    Console.WriteLine(new string('=', 78));
    Console.WriteLine($"SCÉNARIO : {demande.Titre}");
    Console.WriteLine(new string('=', 78));
    Console.WriteLine("Demande utilisateur :");
    Console.WriteLine(demande.Texte);
    Console.WriteLine();

    // Première étape importante de la démo :
    // on ne demande pas au LLM quoi faire.
    // On applique d'abord une décision d'architecture explicite.
    var chemin = routeur.DeterminerChemin(demande);

    Console.WriteLine($"Décision d'architecture : {Libelles.Chemin(chemin)}");
    Console.WriteLine($"Raison : {routeur.ExpliquerDecision(demande)}");
    Console.WriteLine();

    // Deuxième étape :
    // on exécute uniquement le type de traitement adapté au besoin.
    //
    // Ce switch est volontairement visible et lisible :
    // il matérialise l'idée que l'agent IA n'est qu'une option parmi d'autres.
    switch (chemin)
    {
        case CheminTraitement.FonctionCSharp:
            // Ici, on montre que le calcul de remise appartient au domaine
            // du code déterministe. Il n'y a aucune ambiguïté à résoudre.
            var remise = ServiceRemise.CalculerRemise(
                montantCommande: 1200m,
                segmentClient: "Gold");

            Console.WriteLine("Résultat de la fonction C# :");
            Console.WriteLine(remise);
            break;

        case CheminTraitement.WorkflowDeterministe:
            // Ici, le traitement a plusieurs étapes, mais elles sont connues.
            // Cela justifie un workflow ou un service applicatif, pas un agent IA.
            var qualification = WorkflowSupport.Executer(demande.Texte);

            Console.WriteLine("Résultat du workflow :");
            Console.WriteLine(qualification);
            break;

        case CheminTraitement.AgentIA:
            // Ici seulement, on appelle l'agent.
            // La démonstration doit insister sur ce point :
            // l'agent arrive après la décision d'architecture, pas avant.
            Console.WriteLine("Appel de l'agent MAF via Ollama...");
            Console.WriteLine();

            var conseil = await serviceAgent.DemanderConseilAsync(demande);

            Console.WriteLine("Réponse structurée de l'agent :");
            Console.WriteLine($"Décision : {conseil.Decision}");
            Console.WriteLine($"Justification : {conseil.Justification}");
            Console.WriteLine($"Alternative simple : {conseil.AlternativeSimple}");
            Console.WriteLine($"Risque si l'on force l'agent : {conseil.RisqueSiAgentForce}");
            break;
    }
}

// ============================================================================
// Modèle de demande métier
// ----------------------------------------------------------------------------
// Ces types servent à exprimer la nature du problème avant de choisir une
// solution technique.
//
// Ce point est volontairement pédagogique :
// on ne classe pas les demandes selon "IA" ou "pas IA", mais selon leur degré
// d'ouverture, de déterminisme et de complexité.
// ============================================================================

public sealed record DemandeMetier(
    string Code,
    string Titre,
    string Texte,
    NiveauOuverture NiveauOuverture);

public enum NiveauOuverture
{
    // Exemple typique :
    // calculer une remise, valider un format, convertir une donnée.
    // Le résultat attendu est stable et vérifiable.
    Ferme,

    // Exemple typique :
    // qualifier une demande support, appliquer une procédure, router un dossier.
    // Il y a plusieurs étapes, mais elles sont définies.
    Structure,

    // Exemple typique :
    // expliquer une décision, formuler une recommandation, arbitrer entre
    // plusieurs options, dialoguer avec un utilisateur.
    Ouvert
}

public enum CheminTraitement
{
    FonctionCSharp,
    WorkflowDeterministe,
    AgentIA
}

public static class CatalogueDemandes
{
    // Cas volontairement simple.
    // L'intérêt pédagogique est de montrer qu'un agent IA serait ici
    // objectivement plus mauvais qu'une fonction C#.
    public static readonly DemandeMetier CalculRemise = new(
        Code: "CALCUL_REMISE",
        Titre: "Calculer une remise client",
        Texte: "Calcule la remise pour une commande de 1200 euros avec un client Gold.",
        NiveauOuverture: NiveauOuverture.Ferme);

    // Cas intermédiaire.
    // Ce n'est plus un simple calcul, mais cela reste une procédure lisible.
    // Le workflow permet d'organiser les étapes sans donner d'autonomie inutile
    // à un agent IA.
    public static readonly DemandeMetier QualificationSupport = new(
        Code: "QUALIFICATION_SUPPORT",
        Titre: "Qualifier une demande support",
        Texte: "Un utilisateur ne reçoit plus les notifications depuis la dernière mise à jour.",
        NiveauOuverture: NiveauOuverture.Structure);

    // Cas ouvert.
    // La réponse attendue doit être argumentée, nuancée et formulée dans un
    // langage naturel utile à un interlocuteur humain.
    public static readonly DemandeMetier ConseilArchitecture = new(
        Code: "CONSEIL_ARCHITECTURE",
        Titre: "Décider si un agent IA est justifié",
        Texte: "Explique à un chef de projet pourquoi il ne faut pas créer un agent IA pour chaque besoin applicatif.",
        NiveauOuverture: NiveauOuverture.Ouvert);
}

public static class Libelles
{
    public static string Chemin(CheminTraitement chemin) => chemin switch
    {
        CheminTraitement.FonctionCSharp => "fonction C# déterministe",
        CheminTraitement.WorkflowDeterministe => "workflow explicite",
        CheminTraitement.AgentIA => "agent IA contrôlé",
        _ => "chemin inconnu"
    };
}

// ============================================================================
// Décision d'architecture
// ----------------------------------------------------------------------------
// Le routeur est le cœur pédagogique de la démo.
//
// Dans une application réelle, cette logique pourrait être plus riche :
// règles métier, droits utilisateur, type de tâche, coût acceptable, besoin de
// traçabilité, criticité, latence, conformité, etc.
//
// Pour la vidéo, on garde une règle simple afin que le spectateur voie
// clairement le raisonnement.
// ============================================================================

public sealed class RouteurArchitecture
{
    public CheminTraitement DeterminerChemin(DemandeMetier demande)
    {
        // Cette décision est volontairement déterministe.
        //
        // Elle illustre une bonne pratique :
        // le choix d'appeler un agent IA doit être une décision logicielle
        // explicite, et non un réflexe déclenché par toute demande utilisateur.
        return demande.NiveauOuverture switch
        {
            NiveauOuverture.Ferme => CheminTraitement.FonctionCSharp,
            NiveauOuverture.Structure => CheminTraitement.WorkflowDeterministe,
            NiveauOuverture.Ouvert => CheminTraitement.AgentIA,
            _ => CheminTraitement.WorkflowDeterministe
        };
    }

    public string ExpliquerDecision(DemandeMetier demande)
    {
        // Cette méthode sert la narration de la vidéo.
        // Elle transforme une décision technique en justification compréhensible.
        return demande.NiveauOuverture switch
        {
            NiveauOuverture.Ferme =>
                "le besoin est stable, mesurable et réductible à une règle ; un agent ajouterait du coût et de l'incertitude.",

            NiveauOuverture.Structure =>
                "le besoin comporte plusieurs étapes, mais l'ordre et les règles sont connus ; un workflow reste plus lisible.",

            NiveauOuverture.Ouvert =>
                "le besoin réclame une réponse nuancée, contextualisée et difficile à coder sous forme de règles fixes.",

            _ => "le niveau d'ouverture n'est pas reconnu."
        };
    }
}

// ============================================================================
// Cas 1 : fonction C# déterministe
// ----------------------------------------------------------------------------
// Ce bloc représente le cas où l'usage d'un agent IA serait une mauvaise idée.
//
// Pourquoi ?
// - le résultat doit être stable ;
// - le calcul doit être testable ;
// - la règle doit être auditée ;
// - le coût doit être minimal ;
// - aucune ambiguïté linguistique ne justifie un LLM.
// ============================================================================

public static class ServiceRemise
{
    public static string CalculerRemise(decimal montantCommande, string segmentClient)
    {
        // Règle métier volontairement simple :
        // un client Gold obtient 12 % de remise, les autres 5 %.
        //
        // Dans une vraie application, cette règle pourrait venir d'un moteur
        // de règles, d'une base de données ou d'un service métier.
        // Mais elle ne doit pas être inventée dynamiquement par un LLM.
        var taux = segmentClient.Equals("Gold", StringComparison.OrdinalIgnoreCase)
            ? 0.12m
            : 0.05m;

        var remise = montantCommande * taux;
        var totalApresRemise = montantCommande - remise;

        // La sortie est volontairement simple pour la démonstration console.
        // En production, on retournerait plutôt un objet métier typé.
        return $"Remise : {remise:0.00} euros. Total après remise : {totalApresRemise:0.00} euros.";
    }
}

// ============================================================================
// Cas 2 : workflow déterministe
// ----------------------------------------------------------------------------
// Ce bloc représente le cas intermédiaire.
//
// Il y a bien une logique en plusieurs étapes, mais l'ordre des opérations reste
// connu à l'avance. Un workflow ou un service applicatif suffit.
//
// Message à faire passer :
// "plus complexe qu'une fonction" ne veut pas dire "agent IA nécessaire".
// ============================================================================

public static class WorkflowSupport
{
    public static string Executer(string texteUtilisateur)
    {
        // Étape 1 : détecter s'il s'agit d'un incident.
        // Ici, le critère est volontairement simplifié pour rester lisible en vidéo.
        var estIncident = texteUtilisateur.Contains(
            "ne reçoit plus",
            StringComparison.OrdinalIgnoreCase);

        // Étape 2 : identifier le domaine concerné.
        // Là encore, on utilise une règle simple pour illustrer le principe.
        var concerneNotifications = texteUtilisateur.Contains(
            "notifications",
            StringComparison.OrdinalIgnoreCase);

        // Étape 3 : appliquer une priorité.
        // Cette règle est déterministe : elle ne nécessite pas de raisonnement LLM.
        var priorite = estIncident ? "P2" : "P3";

        // Étape 4 : router la demande vers l'équipe appropriée.
        // Le routage est explicite, donc traçable et testable.
        var equipe = concerneNotifications
            ? "Équipe Plateforme / Notifications"
            : "Support général";

        // La sortie résume les décisions du workflow.
        // En production, on retournerait probablement un objet QualificationTicket.
        return $"Incident : {estIncident}. Priorité : {priorite}. Routage : {equipe}.";
    }
}

// ============================================================================
// Cas 3 : agent MAF via Ollama
// ----------------------------------------------------------------------------
// Ce bloc représente le seul cas où l'appel à un agent IA est justifié.
//
// Attention : même ici, l'agent reste contrôlé.
// - il reçoit une consigne précise ;
// - il doit produire une réponse structurée ;
// - sa sortie est validée ;
// - l'application prévoit un fallback si la réponse est inexploitable.
//
// Cette partie est importante pour éviter le mauvais message :
// l'épisode ne dit pas "n'utilisez pas d'agent IA".
// Il dit : "utilisez-le au bon endroit, avec un contrat clair".
// ============================================================================

public sealed class ServiceAgentArchitecture
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly AIAgent _agent;

    public ServiceAgentArchitecture(string urlOllama, string modele)
    {
        // OllamaSharp expose Ollama sous forme de IChatClient.
        // MAF peut donc consommer le modèle local sans que notre code écrive
        // directement des appels HTTP vers l'API Ollama.
        IChatClient chatClient = new OllamaApiClient(new Uri(urlOllama), modele);

        // L'agent reçoit une identité et des instructions de cadrage.
        //
        // Ces instructions ne remplacent pas les règles applicatives :
        // elles définissent seulement le comportement attendu lorsque
        // l'application a déjà décidé que l'agent était pertinent.
        _agent = chatClient.AsAIAgent(
            name: "ConseillerArchitectureDotNet",
            instructions:
                "Tu es un conseiller d'architecture logicielle .NET. " +
                "Tu réponds en français. " +
                "Tu expliques clairement quand un agent IA est justifié. " +
                "Tu rappelles qu'une fonction C#, un service métier ou un workflow sont préférables quand le besoin est fermé ou déterministe. " +
                "Tu dois rester concret, sobre et utile pour un architecte logiciel. " +
                "Tu dois toujours renseigner tous les champs structurés demandés.");
    }

    public async Task<ConseilAgent> DemanderConseilAsync(
        DemandeMetier demande,
        CancellationToken cancellationToken = default)
    {
        // Le prompt est construit à partir de la demande métier.
        // Il ne délègue pas le routage à l'agent.
        // Il demande seulement une explication structurée dans le cas ouvert.
        var prompt = ConstruirePrompt(demande);

        try
        {
            // RunAsync<T> demande à MAF de produire directement un objet typé.
            //
            // Intérêt pédagogique :
            // on évite de montrer une désérialisation JSON manuelle, car ce n'est
            // pas le sujet de l'épisode.
            //
            // Limite importante :
            // un objet typé peut tout de même être incomplet si le modèle ne
            // renseigne pas correctement les champs. C'est pourquoi la validation
            // située juste après reste indispensable.
            var reponse = await _agent.RunAsync<ConseilAgent>(
                prompt,
                session: null,
                serializerOptions: JsonOptions,
                options: null,
                cancellationToken: cancellationToken);

            var conseil = reponse.Result;

            // Premier garde-fou :
            // l'appel peut réussir techniquement, mais ne pas produire l'objet attendu.
            if (conseil is null)
            {
                return ConseilAgent.Indisponible(
                    "L'agent a répondu, mais MAF n'a pas pu produire d'objet ConseilAgent.");
            }

            // Deuxième garde-fou :
            // l'objet peut exister, mais avec des champs vides.
            //
            // C'est précisément le bug rencontré dans les tests précédents :
            // Decision et Justification pouvaient être vides alors que l'alternative
            // était renseignée. Ce cas doit être traité explicitement.
            if (!conseil.EstComplet())
            {
                return ConseilAgent.Indisponible(
                    "L'agent a produit une réponse structurée incomplète. " +
                    "Cela montre pourquoi une application réelle doit valider les sorties du LLM, " +
                    "même lorsqu'elle utilise RunAsync<T>.");
            }

            // Troisième garde-fou léger :
            // on nettoie les espaces parasites avant affichage.
            return conseil.Normaliser();
        }
        catch (Exception ex)
        {
            // Fallback de démonstration.
            //
            // Il permet de garder une captation vidéo exploitable même si :
            // - Ollama n'est pas lancé ;
            // - le modèle n'est pas installé ;
            // - le port local n'est pas disponible ;
            // - l'appel MAF échoue.
            //
            // Dans une vraie application, ce bloc serait remplacé par une gestion
            // d'erreur plus structurée : logs, observabilité, code d'erreur,
            // stratégie de retry, message utilisateur adapté, etc.
            return ConseilAgent.Indisponible(
                "Impossible d'appeler Ollama. Vérifiez : ollama serve puis ollama pull granite4:3b. " +
                $"Détail technique : {ex.Message}");
        }
    }

    private static string ConstruirePrompt(DemandeMetier demande)
    {
        // Le prompt est volontairement explicite.
        //
        // Pourquoi autant de contraintes ?
        // Parce qu'un modèle local, même utilisé via RunAsync<T>, ne garantit pas
        // toujours une sortie complète si le contrat n'est pas suffisamment clair.
        //
        // La démonstration montre donc une bonne pratique :
        // combiner typage, prompt strict et validation applicative.

        return $$"""
        Demande à analyser :
        {{demande.Texte}}

        Contexte de la vidéo :
        Nous voulons montrer qu'un agent IA est utile seulement lorsque le besoin
        est ouvert, ambigu ou conversationnel. Lorsque le besoin est déterministe,
        il faut préférer du code C#, un service métier ou un workflow explicite.

        Tu dois produire une réponse structurée correspondant exactement
        au type ConseilAgent.

        Champs obligatoires à renseigner :

        1. decision
           Une phrase courte indiquant si l'agent IA est justifié.

        2. justification
           Deux ou trois phrases expliquant pourquoi.

        3. alternativeSimple
           Une alternative plus simple si l'agent n'est pas nécessaire,
           par exemple fonction C#, service métier ou workflow explicite.

        4. risqueSiAgentForce
           Le principal risque architectural si l'on force l'usage d'un agent IA.

        Contraintes :
        - tous les champs doivent être renseignés ;
        - aucun champ ne doit être vide ;
        - la réponse doit être en français ;
        - la réponse doit être concrète et exploitable ;
        - ne produis pas de Markdown ;
        - ne produis pas d'introduction ;
        - ne produis pas de conclusion hors de la réponse structurée.
        """;
    }
}

// ============================================================================
// Objet de sortie structuré de l'agent
// ----------------------------------------------------------------------------
// Ce type représente le contrat attendu entre l'application et l'agent.
//
// Il ne suffit pas de "parler au modèle".
// L'application doit exprimer clairement ce qu'elle attend, puis vérifier
// que le résultat est exploitable.
//
// Les attributs Description aident à documenter l'intention de chaque champ.
// Les JsonPropertyName fixent les noms utilisés dans la sortie structurée.
// ============================================================================

[Description("Conseil structuré produit par l'agent pour expliquer le choix d'architecture.")]
public sealed class ConseilAgent
{
    [Description("Décision synthétique, par exemple : agent justifié ou agent non nécessaire.")]
    [JsonPropertyName("decision")]
    public string Decision { get; set; } = string.Empty;

    [Description("Justification courte de la décision.")]
    [JsonPropertyName("justification")]
    public string Justification { get; set; } = string.Empty;

    [Description("Alternative plus simple si l'agent n'est pas nécessaire.")]
    [JsonPropertyName("alternativeSimple")]
    public string AlternativeSimple { get; set; } = string.Empty;

    [Description("Risque principal si l'on force l'utilisation d'un agent IA.")]
    [JsonPropertyName("risqueSiAgentForce")]
    public string RisqueSiAgentForce { get; set; } = string.Empty;

    public bool EstComplet()
    {
        // Validation minimale de robustesse.
        //
        // Elle évite d'afficher une réponse partielle comme si elle était valide.
        // C'est indispensable dans une application réelle, car un LLM peut produire
        // une structure correcte en apparence mais incomplète sur le fond.
        return
            !string.IsNullOrWhiteSpace(Decision) &&
            !string.IsNullOrWhiteSpace(Justification) &&
            !string.IsNullOrWhiteSpace(AlternativeSimple) &&
            !string.IsNullOrWhiteSpace(RisqueSiAgentForce);
    }

    public ConseilAgent Normaliser()
    {
        // Nettoyage cosmétique avant affichage.
        // Cela n'a pas de valeur métier, mais rend la démo plus propre en console.
        Decision = Decision.Trim();
        Justification = Justification.Trim();
        AlternativeSimple = AlternativeSimple.Trim();
        RisqueSiAgentForce = RisqueSiAgentForce.Trim();

        return this;
    }

    public static ConseilAgent Indisponible(string detail) => new()
    {
        // Fallback pédagogique.
        //
        // Plutôt que de laisser la console afficher des champs vides, on retourne
        // une réponse explicite qui montre que le système a détecté le problème.
        Decision = "agent indisponible ou réponse structurée inexploitable",

        Justification = detail,

        AlternativeSimple =
            "Présenter les deux premiers cas sans appel LLM, puis relancer après correction de l'environnement ou du contrat de sortie.",

        RisqueSiAgentForce =
            "Une application qui accepte une sortie LLM partielle peut afficher une décision vide, masquer une erreur et produire un comportement difficile à diagnostiquer."
    };
}
