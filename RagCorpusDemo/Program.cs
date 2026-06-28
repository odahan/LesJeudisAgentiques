/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;
using System.Text.Json;
using System.Text.RegularExpressions;

const string OllamaEndpoint = "http://localhost:11434";
const string ModelName = "granite4:3b";

// Options utilisées par RunAsync<T> pour récupérer une réponse typée.
// On évite volontairement de manipuler explicitement du JSON dans le code applicatif.
var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    PropertyNameCaseInsensitive = true,
    WriteIndented = true
};

// Le client OllamaSharp implémente IChatClient, ce qui permet de le brancher directement à MAF.
IChatClient chatClient = new OllamaApiClient(new Uri(OllamaEndpoint), ModelName);

AIAgent agent = chatClient.AsAIAgent(
    name: "RagCorpusAgent",
    instructions: """
    Tu es un assistant technique interne.
    Tu réponds uniquement avec le contexte fourni dans le message utilisateur.
    Tu dois signaler explicitement les incertitudes, les contradictions et les sources insuffisantes.
    Tu ne dois pas inventer une règle absente du contexte.
    Tous les champs de la réponse structurée doivent être remplis en français.
    """);

Console.OutputEncoding = System.Text.Encoding.UTF8;

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== Démo : le RAG ne corrige pas un mauvais corpus ===");
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Mode naïf : corpus brut");
    Console.WriteLine("2 - Mode contrôlé : corpus filtré");
    Console.WriteLine("3 - Audit déterministe du corpus");
    Console.Write("Choix : ");

    var choice = Console.ReadLine();
    Console.WriteLine();

    if (choice == "0")
        return;

    if (choice == "1")
        await RunRagScenarioAsync(agent, jsonOptions, CorpusMode.Raw);
    else if (choice == "2")
        await RunRagScenarioAsync(agent, jsonOptions, CorpusMode.Controlled);
    else if (choice == "3")
        RunCorpusAudit();
    else
        Console.WriteLine("Choix inconnu.");
}

static async Task RunRagScenarioAsync(AIAgent agent, JsonSerializerOptions jsonOptions, CorpusMode mode)
{
    const string question = "Peut-on rembourser un billet de train sans justificatif ?";

    // On récupère le corpus. Dans une vraie application, ces documents viendraient
    // d'un dossier, d'un SharePoint, d'une base documentaire ou d'un pipeline RAG.
    var corpus = CorpusFactory.CreateCorpus();

    // Le mode contrôlé applique des règles métier avant le retrieval.
    // C'est le point important de la vidéo : le LLM ne doit pas recevoir un vrac documentaire.
    var eligibleDocuments = mode == CorpusMode.Controlled
        ? CorpusQualityGate.FilterEligibleDocuments(corpus)
        : corpus;

    var retrieved = SimpleRetriever.Search(eligibleDocuments, question, top: 4);

    Console.WriteLine($"Question : {question}");
    Console.WriteLine($"Mode : {(mode == CorpusMode.Raw ? "corpus brut" : "corpus contrôlé")}");
    Console.WriteLine();
    Console.WriteLine("Documents transmis à l'agent :");

    foreach (var chunk in retrieved)
    {
        Console.WriteLine($"- {chunk.Document.Id} | {chunk.Document.Status} | {chunk.Document.ValidFrom:yyyy-MM-dd} | score={chunk.Score:0.00}");
        Console.WriteLine($"  {chunk.Document.Title}");
    }

    var prompt = PromptBuilder.Build(question, retrieved, mode);

    try
    {
        // RunAsync<T> demande à MAF de produire une réponse structurée.
        // Selon le fournisseur et le modèle, le respect exact du schéma peut varier ;
        // l'exemple garde donc des consignes simples et des types très explicites.
        var response = await agent.RunAsync<RagAnswer>(
            prompt,
            serializerOptions: jsonOptions);

        var answer = response.Result ?? new RagAnswer(
            "Réponse structurée indisponible.",
            "Le modèle n'a pas renvoyé une structure exploitable.",
            "faible",
            []);

        Console.WriteLine();
        Console.WriteLine("Réponse de l'agent :");
        Console.WriteLine(answer.Answer);
        Console.WriteLine();
        Console.WriteLine($"Justification : {answer.Justification}");
        Console.WriteLine($"Confiance : {answer.Confidence}");
        Console.WriteLine("Sources citées : " + string.Join(", ", answer.Sources));
    }
    catch (Exception ex)
    {
        // En tournage, ce message permet d'expliquer clairement que le problème vient
        // de l'environnement local et non du principe démontré.
        Console.WriteLine("Impossible d'appeler le modèle local.");
        Console.WriteLine("Vérifiez qu'Ollama est lancé et que le modèle granite4:3b est installé.");
        Console.WriteLine(ex.Message);
    }
}

static void RunCorpusAudit()
{
    var corpus = CorpusFactory.CreateCorpus();
    var report = CorpusQualityGate.Audit(corpus);

    Console.WriteLine("Audit déterministe du corpus :");
    Console.WriteLine($"Documents analysés : {report.TotalDocuments}");
    Console.WriteLine($"Documents actifs : {report.ActiveDocuments}");
    Console.WriteLine($"Documents exclus : {report.ExcludedDocuments}");
    Console.WriteLine();

    foreach (var warning in report.Warnings)
        Console.WriteLine("- " + warning);

    Console.WriteLine();
    Console.WriteLine("Message clé : cet audit ne dépend pas du LLM. C'est une responsabilité applicative.");
}

public enum CorpusMode
{
    Raw,
    Controlled
}

public sealed record DocumentChunk(
    string Id,
    string Title,
    string Content,
    string Status,
    DateTime ValidFrom,
    DateTime? ValidUntil,
    string Owner,
    bool IsCanonical,
    int QualityScore);

public sealed record RetrievedChunk(DocumentChunk Document, double Score);

public sealed record RagAnswer(
    string Answer,
    string Justification,
    string Confidence,
    string[] Sources);

public sealed record CorpusAuditReport(
    int TotalDocuments,
    int ActiveDocuments,
    int ExcludedDocuments,
    string[] Warnings);

public static class CorpusFactory
{
    public static List<DocumentChunk> CreateCorpus() =>
    [
        new(
            "RH-TRAIN-2021",
            "Ancienne procédure de remboursement des billets de train",
            "Un billet de train peut être remboursé sans justificatif lorsque le montant est inférieur à 80 euros.",
            "Obsolète",
            new DateTime(2021, 1, 1),
            new DateTime(2023, 12, 31),
            "RH",
            false,
            35),

        new(
            "RH-TRAIN-DRAFT",
            "Note de travail non validée sur les frais de transport",
            "Projet de règle : accepter le remboursement sans justificatif pour simplifier le traitement administratif.",
            "Brouillon",
            new DateTime(2025, 4, 12),
            null,
            "RH",
            false,
            20),

        new(
            "RH-TRAIN-2026",
            "Procédure active de remboursement des billets de train",
            "Depuis le 1er janvier 2026, tout remboursement de billet de train nécessite un justificatif nominatif, quel que soit le montant.",
            "Actif",
            new DateTime(2026, 1, 1),
            null,
            "RH",
            true,
            95),

        new(
            "RH-NOTE-CB",
            "Règle active sur les paiements par carte bancaire",
            "Les frais professionnels payés par carte bancaire doivent être accompagnés d'un reçu ou d'une facture.",
            "Actif",
            new DateTime(2026, 1, 1),
            null,
            "Finance",
            true,
            90),
    ];
}

public static class CorpusQualityGate
{
    public static List<DocumentChunk> FilterEligibleDocuments(IEnumerable<DocumentChunk> corpus)
    {
        var today = DateTime.Today;

        return corpus
            .Where(d => d.Status.Equals("Actif", StringComparison.OrdinalIgnoreCase))
            .Where(d => d.IsCanonical)
            .Where(d => d.ValidUntil is null || d.ValidUntil >= today)
            .Where(d => d.QualityScore >= 70)
            .ToList();
    }

    public static CorpusAuditReport Audit(IEnumerable<DocumentChunk> corpus)
    {
        var docs = corpus.ToList();
        var warnings = new List<string>();
        var today = DateTime.Today;

        foreach (var doc in docs)
        {
            if (!doc.Status.Equals("Actif", StringComparison.OrdinalIgnoreCase))
                warnings.Add($"{doc.Id} : statut non actif ({doc.Status}).");

            if (doc.ValidUntil is not null && doc.ValidUntil < today)
                warnings.Add($"{doc.Id} : document expiré depuis le {doc.ValidUntil:yyyy-MM-dd}.");

            if (!doc.IsCanonical)
                warnings.Add($"{doc.Id} : document non canonique, à exclure du contexte agent.");

            if (doc.QualityScore < 70)
                warnings.Add($"{doc.Id} : score qualité insuffisant ({doc.QualityScore}/100).");
        }

        // Détection volontairement simple : si plusieurs documents parlent de train
        // mais ne portent pas le même statut, on signale un risque de contradiction.
        var trainDocs = docs.Where(d => d.Content.Contains("train", StringComparison.OrdinalIgnoreCase)).ToList();
        if (trainDocs.Select(d => d.Status).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)
            warnings.Add("Plusieurs documents sur les billets de train portent des statuts différents : risque de contradiction métier.");

        var active = FilterEligibleDocuments(docs).Count;
        return new CorpusAuditReport(docs.Count, active, docs.Count - active, warnings.ToArray());
    }
}

public static class SimpleRetriever
{
    public static List<RetrievedChunk> Search(IEnumerable<DocumentChunk> documents, string question, int top)
    {
        var queryTerms = Tokenize(question).ToHashSet(StringComparer.OrdinalIgnoreCase);

        return documents
            .Select(d => new RetrievedChunk(d, Score(d, queryTerms)))
            .Where(r => r.Score > 0)
            .OrderByDescending(r => r.Score)
            .Take(top)
            .ToList();
    }

    private static double Score(DocumentChunk document, HashSet<string> queryTerms)
    {
        var documentTerms = Tokenize(document.Title + " " + document.Content).ToList();
        if (documentTerms.Count == 0)
            return 0;

        var matches = documentTerms.Count(t => queryTerms.Contains(t));
        var score = matches / Math.Sqrt(documentTerms.Count);

        // Bonus léger pour montrer qu'un document canonique peut être favorisé,
        // mais sans masquer les erreurs du corpus brut.
        if (document.IsCanonical)
            score += 0.20;

        return score;
    }

    private static IEnumerable<string> Tokenize(string text) =>
        Regex.Matches(text.ToLowerInvariant(), "[a-zàâäçéèêëîïôöùûüÿñæœ0-9]+")
            .Select(m => m.Value)
            .Where(t => t.Length > 2)
            .Where(t => t is not "une" and not "des" and not "les" and not "pour" and not "avec" and not "sans");
}

public static class PromptBuilder
{
    public static string Build(string question, IReadOnlyCollection<RetrievedChunk> chunks, CorpusMode mode)
    {
        var context = string.Join("\n\n", chunks.Select(c => $"""
        Source: {c.Document.Id}
        Titre: {c.Document.Title}
        Statut: {c.Document.Status}
        Valide depuis: {c.Document.ValidFrom:yyyy-MM-dd}
        Valide jusqu'à: {(c.Document.ValidUntil?.ToString("yyyy-MM-dd") ?? "non précisé")}
        Canonique: {(c.Document.IsCanonical ? "oui" : "non")}
        Contenu: {c.Document.Content}
        """));

        var warning = mode == CorpusMode.Raw
            ? "Attention : ce contexte provient d'un corpus brut et peut contenir des contradictions."
            : "Ce contexte a été filtré par des règles de qualité documentaire avant l'appel au modèle.";

        return $"""
        Question utilisateur : {question}

        {warning}

        Contexte documentaire :
        {context}

        Réponds sous forme structurée compatible avec ce contrat :
        - Answer : réponse finale courte
        - Justification : explication de la décision et des limites éventuelles
        - Confidence : forte, moyenne ou faible
        - Sources : identifiants des sources utilisées
        """;
    }
}
