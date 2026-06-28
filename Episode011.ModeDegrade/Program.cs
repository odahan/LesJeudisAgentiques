/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

using Episode011.ModeDegrade;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var service = new ResilientAgentTriageService();

Console.WriteLine("Épisode 011 - Le mode dégradé");
Console.WriteLine("Modèle local attendu : Ollama + granite4:3b");
Console.WriteLine();

while (true)
{
    Console.WriteLine("Choisissez un scénario :");
    Console.WriteLine("0 - Quitter");
    Console.WriteLine("1 - Mode IA nominal");
    Console.WriteLine("2 - Simulation timeout IA");
    Console.WriteLine("3 - Simulation Ollama indisponible");
    Console.WriteLine("4 - Simulation sortie structurée invalide");
    Console.WriteLine("5 - Fallback déterministe direct");
    Console.Write("> ");

    var choix = Console.ReadLine();
    if (choix == "0")
    {
        return;
    }

    if (!int.TryParse(choix, out var valeur) || valeur < 1 || valeur > 5)
    {
        Console.WriteLine("Choix invalide.");
        Console.WriteLine();
        continue;
    }

    var scenario = (ScenarioDemo)valeur;

    Console.Clear();
    Console.WriteLine($"Scénario sélectionné : {scenario}");
    Console.WriteLine();
    Console.WriteLine();
    Console.WriteLine("Demande exemple :");
    Console.WriteLine("Je suis bloqué en production, impossible de me connecter au compte client.");
    Console.WriteLine();

    var demande = "Je suis bloqué en production, impossible de me connecter au compte client.";

    var debut = DateTimeOffset.UtcNow;
    var resultat = await service.ClasserAsync(demande, scenario, CancellationToken.None);
    var duree = DateTimeOffset.UtcNow - debut;

    Console.WriteLine("Résultat");
    Console.WriteLine($"- Origine       : {resultat.Origine}");
    Console.WriteLine($"- Catégorie     : {resultat.Categorie}");
    Console.WriteLine($"- Décision      : {resultat.Decision}");
    Console.WriteLine($"- Confiance     : {resultat.Confiance:0.00}");
    Console.WriteLine($"- Explication   : {resultat.Explication}");
    Console.WriteLine($"- Cause bascule : {resultat.CauseBascule ?? "aucune"}");
    Console.WriteLine($"- Durée         : {duree.TotalMilliseconds:0} ms");
    Console.WriteLine();
}
