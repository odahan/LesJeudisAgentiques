/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using AgentCiCd.Core;

Console.OutputEncoding = System.Text.Encoding.UTF8;

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== Démo CI/CD - tester un agent sans appeler le LLM ===");
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Exécuter l'agent réel avec Ollama granite4:3b");
    Console.WriteLine("2 - Montrer la commande de test CI/CD déterministe");
    Console.Write("Choix : ");

    var choice = Console.ReadLine();
    Console.WriteLine();

    switch (choice)
    {
        case "0":
            return;

        case "1":
            await RunRealAgentAsync();
            break;

        case "2":
            ShowDeterministicTestCommand();
            break;

        case "3":
            ShowFilmingScenario();
            break;

        default:
            Console.WriteLine("Choix inconnu. Recommencez avec 0, 1, 2 ou 3.");
            break;
    }
}

static async Task RunRealAgentAsync()
{
    Console.WriteLine("Cette option appelle le vrai modèle local via Ollama.");
    Console.WriteLine("Elle sert à montrer le comportement applicatif, pas à exécuter la CI/CD.");
    Console.WriteLine();

    Console.Write("Demande utilisateur [Entrée = exemple] : ");
    var request = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(request))
    {
        request = "Le client ne parvient pas à se connecter à son espace de support.";
    }

    try
    {
        // Ici seulement, on utilise le vrai agent MAF connecté à Ollama.
        var agent = SupportTicketAgentFactory.CreateWithOllama();
        var result = await agent.HandleAsync(request);

        Console.WriteLine();
        Console.WriteLine("Décision finale de l'agent :");
        Console.WriteLine($"- Action    : {result.FinalAction}");
        Console.WriteLine($"- Catégorie : {result.Category}");
        Console.WriteLine($"- Risque    : {result.RiskScore}");
        Console.WriteLine($"- Raison    : {result.Reason}");
    }
    catch (Exception ex)
    {
        Console.WriteLine("Impossible d'exécuter l'agent réel.");
        Console.WriteLine("Vérifiez qu'Ollama est lancé et que le modèle granite4:3b est installé.");
        Console.WriteLine($"Erreur : {ex.Message}");
    }
}

static void ShowDeterministicTestCommand()
{
    Console.WriteLine("Dans la CI/CD, on n'appelle pas Ollama et on n'appelle pas le vrai LLM.");
    Console.WriteLine("On exécute uniquement les tests automatisés avec un double déterministe.");
    Console.WriteLine();
    Console.WriteLine("Commande à lancer à la racine de la solution :");
    Console.WriteLine("dotnet test --configuration Release");
}

static void ShowFilmingScenario()
{
    Console.WriteLine("Scénario conseillé :");
    Console.WriteLine("1. Montrer rapidement le menu CLI.");
    Console.WriteLine("2. Exécuter l'option 1 pour prouver que l'agent réel existe.");
    Console.WriteLine("3. Expliquer que cette option ne doit pas être utilisée dans la CI/CD.");
    Console.WriteLine("4. Basculer sur les tests MSTest et le double DeterministicChatClient.");
    Console.WriteLine("5. Lancer : dotnet test --configuration Release");
    Console.WriteLine("6. Conclure : la CI valide l'orchestration, les garde-fous et les contrats, pas la créativité du modèle.");
}
