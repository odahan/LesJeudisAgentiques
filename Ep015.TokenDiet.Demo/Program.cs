/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using System.Diagnostics;
using Microsoft.Agents.AI;
using OllamaSharp;

namespace EP015.Demo.TokensRegime;

internal static class Program
{
    private const string ModeleParDefaut = "granite4:3b";
    private static readonly Uri UrlOllamaParDefaut = new("http://localhost:11434");

    public static async Task Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.Title = "Épisode 15 - Mettez vos tokens au régime";

        AfficherTitre();

        // Le déroulement de la démo reste inchangé :
        // 0 - quitter ;
        // 1 - envoyer le dossier brut ;
        // 2 - envoyer le contexte réduit ;
        // 3 - comparer les deux scénarios.
        // Correction importante : chaque appel crée un agent neuf afin d'éviter
        // toute ambiguïté liée à un éventuel historique conversationnel interne.
        var dossier = await DossierVolumineux.ChargerAsync();
        var reducteur = new ReducteurContexte();

        while (true)
        {
            AfficherMenu();
            var choix = Console.ReadLine()?.Trim();

            switch (choix)
            {
                case "0":
                    Console.WriteLine("Fin de la démo.");
                    return;

                case "1":
                    await ExecuterCasBrutAsync(dossier);
                    break;

                case "2":
                    await ExecuterCasReduitAsync(dossier, reducteur);
                    break;

                case "3":
                    await ExecuterComparaisonCompleteAsync(dossier, reducteur);
                    break;

                default:
                    Console.WriteLine("Choix non reconnu. Utilisez 0, 1, 2 ou 3.");
                    break;
            }

            Console.WriteLine();
            Console.WriteLine("Appuyez sur Entrée pour revenir au menu...");
            Console.ReadLine();
        }
    }

    private static ChatClientAgent CreerAgent()
    {
        var modele = Environment.GetEnvironmentVariable("OLLAMA_MODEL");
        if (string.IsNullOrWhiteSpace(modele))
        {
            modele = ModeleParDefaut;
        }

        var urlOllama = Environment.GetEnvironmentVariable("OLLAMA_URL");
        var uriOllama = string.IsNullOrWhiteSpace(urlOllama)
            ? UrlOllamaParDefaut
            : new Uri(urlOllama);

        // OllamaApiClient implémente IChatClient. MAF peut donc l'utiliser directement
        // sans adaptateur spécifique.
        var chatClient = new OllamaApiClient(uriOllama, modele);

        return new ChatClientAgent(
            chatClient,
            new ChatClientAgentOptions
            {
                Name = "AgentAnalyseSupport",

                // Dans Microsoft.Agents.AI v1.0.0-rc2, les instructions système
                // passent par ChatOptions. On conserve ainsi les mêmes consignes
                // sans utiliser une propriété inexistante sur ChatClientAgentOptions.
                ChatOptions = new()
                {
                    Instructions = PromptSysteme.Charger()
                }
            });
    }

    private static async Task ExecuterCasBrutAsync(string dossier)
    {
        Console.Clear();
        AfficherSection("CAS 1 - Prompt brut : on envoie tout le dossier au modèle");

        var contexte = new ContextePrepare(
            Nom: "Dossier brut",
            Texte: dossier,
            Description: "Aucun filtrage : tout le dossier client est transmis au modèle.");

        var prompt = PromptUtilisateur.CreerPromptAnalyse(
            titreCas: "Cas brut",
            contexte: contexte.Texte,
            commentaire: "Le contexte ci-dessous contient volontairement trop d'informations. Analyse malgré tout la demande.");

        AfficherVolumeContexte(contexte, prompt);

        var mesure = await AppelLlm.ExecuterAsync(
            agent: CreerAgent(),
            nomDuCas: "Prompt brut",
            contexte: contexte,
            prompt: prompt);

        AfficherMesure(mesure);
    }

    private static async Task ExecuterCasReduitAsync(string dossier, ReducteurContexte reducteur)
    {
        Console.Clear();
        AfficherSection("CAS 2 - Prompt réduit : on ne garde que le contexte utile");

        // La réduction est volontairement déterministe. Ce n'est pas un second appel LLM.
        // Elle représente le travail que l'application doit faire avant l'appel au modèle :
        // sélectionner les faits utiles, retirer les annexes parasites et stabiliser l'entrée.
        var contexteReduit = reducteur.Reduire(dossier);
        var contexte = new ContextePrepare(
            Nom: "Contexte réduit",
            Texte: contexteReduit,
            Description: "Filtrage applicatif : seules les informations utiles à la décision sont transmises.");

        var prompt = PromptUtilisateur.CreerPromptAnalyse(
            titreCas: "Cas réduit",
            contexte: contexte.Texte,
            commentaire: "Le contexte ci-dessous a été réduit avant l'appel au modèle. Analyse uniquement les éléments fournis.");

        AfficherVolumeContexte(contexte, prompt);

        var mesure = await AppelLlm.ExecuterAsync(
            agent: CreerAgent(),
            nomDuCas: "Prompt réduit",
            contexte: contexte,
            prompt: prompt);

        AfficherMesure(mesure);
    }

    private static async Task ExecuterComparaisonCompleteAsync(string dossier, ReducteurContexte reducteur)
    {
        Console.Clear();
        AfficherSection("COMPARAISON - Prompt brut contre prompt réduit");

        var contexteBrut = new ContextePrepare(
            Nom: "Dossier brut",
            Texte: dossier,
            Description: "Aucun filtrage.");

        var promptBrut = PromptUtilisateur.CreerPromptAnalyse(
            titreCas: "Cas brut",
            contexte: contexteBrut.Texte,
            commentaire: "Le contexte ci-dessous contient volontairement trop d'informations. Analyse malgré tout la demande.");

        var contexteReduit = new ContextePrepare(
            Nom: "Contexte réduit",
            Texte: reducteur.Reduire(dossier),
            Description: "Filtrage applicatif avant appel LLM.");

        var promptReduit = PromptUtilisateur.CreerPromptAnalyse(
            titreCas: "Cas réduit",
            contexte: contexteReduit.Texte,
            commentaire: "Le contexte ci-dessous a été réduit avant l'appel au modèle. Analyse uniquement les éléments fournis.");

        // On utilise deux agents distincts pour éviter que le second appel ne bénéficie
        // d'un historique créé par le premier. La comparaison porte uniquement sur
        // le contexte envoyé, pas sur une conversation accumulée.
        var mesureBrute = await AppelLlm.ExecuterAsync(CreerAgent(), "Prompt brut", contexteBrut, promptBrut);
        var mesureReduite = await AppelLlm.ExecuterAsync(CreerAgent(), "Prompt réduit", contexteReduit, promptReduit);

        AfficherComparaison(mesureBrute, mesureReduite);
    }

    private static void AfficherTitre()
    {
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("Épisode 15 - Mettez vos tokens au régime !");
        Console.WriteLine("Coût, latence, entrées volumineuses");
        Console.ResetColor();
        Console.WriteLine();
        Console.WriteLine("Objectif : comparer un prompt brut avec un contexte réduit avant l'appel LLM.");
        Console.WriteLine("La réponse LLM est traitée en texte brut, sans JSON typé.");
        Console.WriteLine();
    }

    private static void AfficherMenu()
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("Menu de démonstration");
        Console.ResetColor();
        Console.WriteLine("0 - Quitter");
        Console.WriteLine("1 - Cas brut : envoyer tout le dossier au modèle");
        Console.WriteLine("2 - Cas réduit : envoyer seulement le contexte utile");
        Console.WriteLine("3 - Comparaison complète : brut puis réduit");
        Console.Write("Votre choix : ");
    }

    private static void AfficherSection(string titre)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(titre);
        Console.WriteLine(new string('=', titre.Length));
        Console.ResetColor();
        Console.WriteLine();
    }

    private static void AfficherVolumeContexte(ContextePrepare contexte, string prompt)
    {
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine("Volume avant appel LLM");
        Console.ResetColor();
        Console.WriteLine($"Contexte              : {contexte.Nom}");
        Console.WriteLine($"Description           : {contexte.Description}");
        Console.WriteLine($"Caractères contexte   : {contexte.Texte.Length:N0}");
        Console.WriteLine($"Tokens contexte approx: {EstimationTokens.Estimer(contexte.Texte):N0}");
        Console.WriteLine($"Caractères prompt     : {prompt.Length:N0}");
        Console.WriteLine($"Tokens prompt approx  : {EstimationTokens.Estimer(prompt):N0}");
        Console.WriteLine();
    }

    private static void AfficherMesure(MesureAppel mesure)
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"Résultat - {mesure.NomDuCas}");
        Console.ResetColor();
        Console.WriteLine($"Caractères du contexte : {mesure.CaracteresContexte:N0}");
        Console.WriteLine($"Tokens contexte estimés: {mesure.TokensContexteEstimes:N0}");
        Console.WriteLine($"Caractères du prompt   : {mesure.CaracteresPrompt:N0}");
        Console.WriteLine($"Tokens prompt estimés  : {mesure.TokensPromptEstimes:N0}");
        Console.WriteLine($"Durée de l'appel       : {mesure.Duree.TotalSeconds:N1} s");
        Console.WriteLine($"FinishReason           : {mesure.FinishReason}");
        Console.WriteLine($"Statut                 : {StatutLisible(mesure)}");
        Console.WriteLine($"Prompt sauvegardé      : {mesure.CheminPromptSauvegarde}");

        if (!mesure.Succes)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine();
            Console.WriteLine("L'appel LLM a échoué. La mesure de volume reste exploitable.");
            Console.WriteLine(mesure.Erreur);
            Console.ResetColor();
            return;
        }

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Réponse texte brut du modèle");
        Console.ResetColor();
        Console.WriteLine(mesure.ReponseTexte);
    }

    private static void AfficherComparaison(MesureAppel brute, MesureAppel reduite)
    {
        AfficherSection("Synthèse comparative");

        Console.WriteLine($"Prompt brut   : {brute.CaracteresPrompt:N0} caractères, ~{brute.TokensPromptEstimes:N0} tokens, {brute.Duree.TotalSeconds:N1} s");
        Console.WriteLine($"Prompt réduit : {reduite.CaracteresPrompt:N0} caractères, ~{reduite.TokensPromptEstimes:N0} tokens, {reduite.Duree.TotalSeconds:N1} s");
        Console.WriteLine();

        var reductionCaracteres = PourcentageReduction(brute.CaracteresPrompt, reduite.CaracteresPrompt);
        var reductionTokens = PourcentageReduction(brute.TokensPromptEstimes, reduite.TokensPromptEstimes);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"Réduction caractères : {reductionCaracteres:N1} %");
        Console.WriteLine($"Réduction tokens     : {reductionTokens:N1} %");
        Console.ResetColor();
        Console.WriteLine();

        Console.WriteLine("Point important à noter :");
        Console.WriteLine("on ne gagne pas seulement des tokens ; on réduit aussi le bruit cognitif fourni au modèle.");
        Console.WriteLine("L'architecture ne doit pas tout envoyer au LLM. Elle doit sélectionner le contexte utile.");
    }

    private static string StatutLisible(MesureAppel mesure)
    {
        if (!mesure.Succes)
        {
            return "Échec";
        }

        return mesure.FinishReason.Equals("length", StringComparison.OrdinalIgnoreCase)
            ? "Réponse tronquée"
            : "Succès";
    }

    private static double PourcentageReduction(int valeurInitiale, int valeurFinale)
    {
        if (valeurInitiale <= 0)
        {
            return 0;
        }

        return 100.0 * (valeurInitiale - valeurFinale) / valeurInitiale;
    }
}

internal static class PromptSysteme
{
    public static string Charger()
    {
        var chemin = Path.Combine(AppContext.BaseDirectory, "Prompts", "systeme_agent.txt");
        return File.Exists(chemin)
            ? File.ReadAllText(chemin)
            : "Tu es un assistant d'analyse support. Réponds en français, en texte brut, sans JSON.";
    }
}

internal static class PromptUtilisateur
{
    public static string CreerPromptAnalyse(string titreCas, string contexte, string commentaire)
    {
        // Le format de sortie reste structuré pour la lisibilité en vidéo,
        // mais il ne s'agit pas d'un contrat JSON. On évite donc la désérialisation
        // et la démo ne peut plus échouer sur un objet JSON incomplet.
        return $$"""
        {{titreCas}}

        {{commentaire}}

        Mission :
        Analyse la situation d'un ticket de support et propose une décision opérationnelle.

        Contraintes de réponse :
        - réponds uniquement en texte brut ;
        - n'utilise pas de JSON ;
        - n'utilise pas de tableau Markdown ;
        - limite la réponse à quatre lignes maximum ;
        - utilise exactement les libellés suivants : Décision, Raison principale, Risque, Action recommandée.

        Contexte fourni à l'agent :
        --- DÉBUT CONTEXTE ---
        {{contexte}}
        --- FIN CONTEXTE ---
        """;
    }
}

internal static class AppelLlm
{
    public static async Task<MesureAppel> ExecuterAsync(
        ChatClientAgent agent,
        string nomDuCas,
        ContextePrepare contexte,
        string prompt)
    {
        var chronometre = Stopwatch.StartNew();
        var cheminPrompt = await SauvegarderPromptAsync(nomDuCas, prompt);

        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(180));

            // Appel MAF en texte brut : pas de RunAsync<T> métier, pas de JSON attendu.
            var reponseAgent = await agent.RunAsync(
                prompt,
                session: null,
                options: null,
                cancellationToken: timeout.Token);

            chronometre.Stop();

            return new MesureAppel(
                NomDuCas: nomDuCas,
                CaracteresContexte: contexte.Texte.Length,
                TokensContexteEstimes: EstimationTokens.Estimer(contexte.Texte),
                CaracteresPrompt: prompt.Length,
                TokensPromptEstimes: EstimationTokens.Estimer(prompt),
                Duree: chronometre.Elapsed,
                FinishReason: ExtraireFinishReason(reponseAgent),
                ReponseTexte: ExtraireTexte(reponseAgent),
                CheminPromptSauvegarde: cheminPrompt,
                Succes: true,
                Erreur: null);
        }
        catch (Exception ex)
        {
            chronometre.Stop();

            return new MesureAppel(
                NomDuCas: nomDuCas,
                CaracteresContexte: contexte.Texte.Length,
                TokensContexteEstimes: EstimationTokens.Estimer(contexte.Texte),
                CaracteresPrompt: prompt.Length,
                TokensPromptEstimes: EstimationTokens.Estimer(prompt),
                Duree: chronometre.Elapsed,
                FinishReason: "Non disponible",
                ReponseTexte: string.Empty,
                CheminPromptSauvegarde: cheminPrompt,
                Succes: false,
                Erreur: $"{ex.GetType().Name} : {ex.Message}");
        }
    }

    private static async Task<string> SauvegarderPromptAsync(string nomDuCas, string prompt)
    {
        // Ces fichiers permettent de vérifier précisément ce qui a été envoyé au modèle.
        // C'est utile en répétition de tournage, notamment lorsque les chiffres semblent suspects.
        var dossierSorties = Path.Combine(AppContext.BaseDirectory, "Sorties");
        Directory.CreateDirectory(dossierSorties);

        var nomFichier = nomDuCas
            .ToLowerInvariant()
            .Replace(" ", "_")
            .Replace("é", "e")
            .Replace("è", "e")
            .Replace("ê", "e")
            .Replace("à", "a")
            .Replace("ù", "u")
            .Replace("ç", "c");

        var chemin = Path.Combine(dossierSorties, $"{nomFichier}.txt");
        await File.WriteAllTextAsync(chemin, prompt);
        return chemin;
    }

    private static string ExtraireTexte(object? reponseAgent)
    {
        if (reponseAgent is null)
        {
            return string.Empty;
        }

        var proprieteText = reponseAgent.GetType().GetProperty("Text");
        var texte = proprieteText?.GetValue(reponseAgent)?.ToString();

        if (!string.IsNullOrWhiteSpace(texte))
        {
            return texte.Trim();
        }

        return reponseAgent.ToString()?.Trim() ?? string.Empty;
    }

    private static string ExtraireFinishReason(object? reponseAgent)
    {
        if (reponseAgent is null)
        {
            return "Non disponible";
        }

        var propriete = reponseAgent.GetType().GetProperty("FinishReason");
        return propriete?.GetValue(reponseAgent)?.ToString() ?? "Non disponible";
    }
}

internal sealed class ReducteurContexte
{
    public string Reduire(string dossier)
    {
        var lignes = dossier
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(EstLigneConservee)
            .ToList();

        // La synthèse est déterministe : elle ne consomme aucun appel LLM.
        // Elle donne au modèle un contexte compact, orienté décision.
        var synthese = new[]
        {
            "Synthèse applicative avant appel LLM :",
            "- Incident de facturation bloquant en production chez Alpha Nord.",
            "- Le SLA du contrat impose une priorisation forte.",
            "- Les factures ne sont pas perdues ; elles restent en attente dans le système source.",
            "- Le bruit documentaire, les demandes secondaires et les notes de réunion ont été retirés.",
            string.Empty,
            "Faits conservés :"
        };

        return string.Join(Environment.NewLine, synthese.Concat(lignes));
    }

    private static bool EstLigneConservee(string ligne)
    {
        // Filtrage volontairement strict pour que l'écart entre les deux cas soit net.
        // On ne conserve pas toutes les lignes contenant le mot "décision" ou "production",
        // car les notes parasites en contiennent aussi. Le filtrage par mots-clés génériques
        // rendait la démo trop peu lisible.
        var prefixesConserves = new[]
        {
            "Ticket principal :",
            "Client :",
            "Contrat :",
            "Situation :",
            "Impact :",
            "Urgence déclarée :",
            "Risque :",
            "Demande du client :",
            "Contrainte importante :",
            "Note support :",
            "Action déjà tentée :",
            "Point métier :",
            "Décision attendue :",
            "Log 08:42 :",
            "Log 08:44 :",
            "Log 08:45 :",
            "Log 08:47 :",
            "Log 08:52 :"
        };

        return prefixesConserves.Any(prefixe => ligne.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase));
    }
}

internal static class DossierVolumineux
{
    public static async Task<string> ChargerAsync()
    {
        var chemin = Path.Combine(AppContext.BaseDirectory, "Donnees", "dossier_support_volumineux.txt");

        if (!File.Exists(chemin))
        {
            throw new FileNotFoundException("Le fichier de données de la démo est introuvable.", chemin);
        }

        return await File.ReadAllTextAsync(chemin);
    }
}

internal static class EstimationTokens
{
    public static int Estimer(string texte)
    {
        // Estimation volontairement simple pour la démo orale : en français technique,
        // un token correspond souvent à environ 3 à 4 caractères. On utilise ici 4
        // pour obtenir un ordre de grandeur lisible, pas une facturation exacte.
        if (string.IsNullOrEmpty(texte))
        {
            return 0;
        }

        return Math.Max(1, (int)Math.Ceiling(texte.Length / 4.0));
    }
}

internal sealed record ContextePrepare(
    string Nom,
    string Texte,
    string Description);

internal sealed record MesureAppel(
    string NomDuCas,
    int CaracteresContexte,
    int TokensContexteEstimes,
    int CaracteresPrompt,
    int TokensPromptEstimes,
    TimeSpan Duree,
    string FinishReason,
    string ReponseTexte,
    string CheminPromptSauvegarde,
    bool Succes,
    string? Erreur);
