/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using RagMetierDemo;

Console.OutputEncoding = System.Text.Encoding.UTF8;

await DemoDatabase.InitializeAsync();

var documentRepository = new DocumentRepository(DemoDatabase.ConnectionString);
var productRepository = new ProductRepository(DemoDatabase.ConnectionString);
var vectorSearch = new VectorSearchService(documentRepository);
var lexicalSearch = new LexicalSearchService(documentRepository);
var filters = new BusinessFilterService();
var reranker = new Reranker();
var pipeline = new RetrievalPipeline(vectorSearch, lexicalSearch, productRepository, filters, reranker);
var answerService = new MafAnswerService();

Console.WriteLine("RAG métier : vectoriser ne suffit pas");
Console.WriteLine("====================================");
Console.WriteLine("Cette démo montre que le top-k vectoriel n'est pas un contexte métier.");

while (true)
{
    Console.WriteLine();
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Question métier nominale : pipeline complet + réponse MAF");
    Console.WriteLine("2 - Comparer top-k naïf et pipeline métier");
    Console.WriteLine("3 - Question hors corpus : refus déterministe");
    Console.WriteLine("4 - Question métier insuffisamment documentée");
    Console.WriteLine("5 - Saisir une question libre");
    Console.Write("Choix : ");

    var choice = Console.ReadLine()?.Trim();
    Console.WriteLine();

    if (choice == "0") return;

    switch (choice)
    {
        case "1":
            await RunFullAsync(DemoQuestions.Nominal, pipeline, answerService);
            break;
        case "2":
            await CompareNaiveAndBusinessAsync(DemoQuestions.Nominal, pipeline);
            break;
        case "3":
            await RunFullAsync(DemoQuestions.HorsCorpus, pipeline, answerService);
            break;
        case "4":
            await RunFullAsync(DemoQuestions.Insuffisante, pipeline, answerService);
            break;
        case "5":
            Console.Write("Question : ");
            var question = Console.ReadLine() ?? string.Empty;
            await RunFullAsync(question, pipeline, answerService);
            break;
        default:
            Console.WriteLine("Choix non reconnu.");
            break;
    }
}

static async Task CompareNaiveAndBusinessAsync(string question, RetrievalPipeline pipeline)
{
    Console.WriteLine("Question : " + question);
    Console.WriteLine();

    Console.WriteLine("--- Top-k vectoriel naïf ---");
    var naive = await pipeline.RunNaiveTopKAsync(question);
    DisplayCandidates(naive);

    Console.WriteLine();
    Console.WriteLine("--- Pipeline métier filtré, fusionné et reclassé ---");
    var business = await pipeline.RunBusinessPipelineAsync(question);
    DisplayDecision(business);
}

static async Task RunFullAsync(string question, RetrievalPipeline pipeline, MafAnswerService answerService)
{
    Console.WriteLine("Question : " + question);
    Console.WriteLine();

    var decision = await pipeline.RunBusinessPipelineAsync(question);
    DisplayDecision(decision);

    Console.WriteLine();
    Console.WriteLine("--- Réponse finale ---");
    var answer = await answerService.AnswerAsync(decision);
    Console.WriteLine($"Décision : {answer.Decision}");
    Console.WriteLine($"Réponse : {answer.Answer}");
    Console.WriteLine("Sources : " + (answer.SourceIds.Length == 0 ? "-" : string.Join(", ", answer.SourceIds)));
    Console.WriteLine("Justification : " + answer.Justification);
}

static void DisplayDecision(RetrievalDecision decision)
{
    Console.WriteLine("Question normalisée : " + decision.NormalizedQuestion);
    Console.WriteLine("Produit détecté : " + (string.IsNullOrWhiteSpace(decision.DetectedProduct) ? "-" : decision.DetectedProduct));
    Console.WriteLine("Filtres appliqués : " + string.Join(" ; ", decision.AppliedFilters));

    if (decision.StructuredFact is not null)
    {
        Console.WriteLine($"Donnée structurée : {decision.StructuredFact.ProductReference}, procédure {decision.StructuredFact.QualityProcedureId}, statut {decision.StructuredFact.Status}");
    }

    Console.WriteLine("Décision récupération : " + decision.DecisionReason);
    DisplayCandidates(decision.Candidates);
}

static void DisplayCandidates(IReadOnlyList<SearchCandidate> candidates)
{
    if (candidates.Count == 0)
    {
        Console.WriteLine("Aucun candidat.");
        return;
    }

    foreach (var candidate in candidates)
    {
        Console.WriteLine($"[{candidate.Score:0.00}] {candidate.Source,-7} {candidate.Document.Id} - {candidate.Document.Title}");
        Console.WriteLine($"       Produit={candidate.Document.ProductReference}, Version={candidate.Document.Version}, Statut={candidate.Document.Status}, Type={candidate.Document.SourceType}");
        Console.WriteLine("       " + candidate.Reason);
    }
}
