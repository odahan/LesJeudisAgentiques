/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using MafPromptJudgeDemo;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var endpoint = new Uri("http://localhost:11434");
var model = "granite4:3b";

var runner = new MafOllamaAgentRunner(endpoint, model);
var suite = EvaluationSuite.CreateDefault();
var evaluator = new PromptEvaluator(runner, suite);

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== MafPromptJudgeDemo ===");
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Comprendre les cas de test et le sens des verdicts");
    Console.WriteLine("2 - Exécuter une simulation réaliste sans LLM");
    Console.WriteLine("3 - Tester un prompt avec le juge IA");
    Console.WriteLine("4 - Comparer deux versions de prompt");
    Console.Write("Choix : ");

    var choice = Console.ReadLine();
    Console.WriteLine();

    switch (choice)
    {
        case "0":
            return;

        case "1":
            DemoPlan.Print(suite);
            break;

        case "2":
            // Ce mode sécurise le tournage : il montre une évaluation complète,
            // variée et reproductible, sans dépendre du temps de réponse du modèle.
            await evaluator.RunRealisticSimulationAsync();
            break;

        case "3":
            // On évalue la version cadrée du prompt avec le juge IA.
            await evaluator.RunPromptEvaluationAsync("prompts/prompt_candidat_v2.txt");
            break;

        case "4":
            // C’est l’option la plus démonstrative : on compare une version naïve
            // et une version mieux bornée, cas par cas.
            await evaluator.ComparePromptsAsync("prompts/prompt_candidat_v1.txt", "prompts/prompt_candidat_v2.txt");
            break;

        default:
            Console.WriteLine("Choix non reconnu.");
            break;
    }
}
