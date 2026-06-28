/*
FR : Code fourni pour un usage privé et pédagogique uniquement, sans garantie ; toute autre utilisation est interdite. Consultez LICENCE.MD.
EN: Code provided for private educational use only, without warranty; any other use is prohibited. See LICENCE.MD.
© Olivier Dahan 2026
*/

// Démo CLI .NET 9 - Filtrage de tools selon les droits utilisateur.
// Objectif : montrer le pattern RBAC sans dépendre d'un appel LLM pendant le tournage.
// Dans une application réelle, le catalogue produit ici serait passé à l'agent MAF.

using System.Text.RegularExpressions;


internal class Program
{
 
    private static void Main(string[] args)
    {
        var role = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "anonymous";
        var request = args.Length > 1 ? string.Join(' ', args.Skip(1)) : "Supprime le ticket 42";

        // Menu de sélection du rôle si aucun argument n'est fourni
        if (args.Length == 0)
        {
            role = DisplayRoleSelectionMenu();
        }

        var user = UserContext.FromRole(role);
        var catalog = ToolCatalogFactory.CreateToolsFor(user);

        Console.WriteLine($"Utilisateur : {user.DisplayName}");
        Console.WriteLine($"Rôles       : {string.Join(", ", user.Roles)}");
        Console.WriteLine($"Demande     : {request}");
        Console.WriteLine();

        Console.WriteLine("Tools visibles par l'agent :");
        foreach (var tool in catalog)
        {
            Console.WriteLine($"- {tool.Name} : {tool.Description}");
        }

        Console.WriteLine();

        // Ce sélecteur simule le choix d'un agent.
        // Il ne doit jamais décider des droits : il choisit seulement parmi les tools visibles.
        var requestedTool = NaiveAgentToolSelector.SelectTool(request, catalog);

        if (requestedTool is null)
        {
            Console.WriteLine("Décision agent : aucun tool autorisé");
            Console.WriteLine("Réponse        : action non autorisée ou demande hors périmètre.");
            return;
        }

        Console.WriteLine($"Décision agent : {requestedTool.Name}");

        try
        {
            // Deuxième verrou : la tool vérifie encore l'autorisation à l'exécution.
            var result = requestedTool.Execute(user, request);
            Console.WriteLine($"Résultat       : {result}");
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine("Résultat       : action bloquée par la vérification serveur.");
            Console.WriteLine($"Détail         : {ex.Message}");
        }
    }

    private static string DisplayRoleSelectionMenu()
    {
        var roles = new[]
        {
            ("anonymous", "Utilisateur anonyme"),
            ("support", "Technicien support"),
            ("manager", "Manager"),
            ("admin", "Administrateur")
        };

        Console.WriteLine("=== Sélection du rôle utilisateur ===");
        Console.WriteLine();

        for (int i = 0; i < roles.Length; i++)
        {
            Console.WriteLine($"{i + 1}. {roles[i].Item2} ({roles[i].Item1})");
        }

        Console.WriteLine();
        Console.Write("Choisissez un rôle (1-4) : ");

        if (int.TryParse(Console.ReadLine(), out int choice) && choice >= 1 && choice <= roles.Length)
        {
            Console.WriteLine();
            return roles[choice - 1].Item1;
        }

        Console.WriteLine("Choix invalide, rôle 'anonymous' sélectionné par défaut.");
        Console.WriteLine();
        return "anonymous";
    }
}

public sealed record UserContext(string DisplayName, IReadOnlySet<string> Roles)
{
    public bool IsInRole(string role) => Roles.Contains(role, StringComparer.OrdinalIgnoreCase);

    public static UserContext FromRole(string role) => role switch
    {
        "anonymous" => new UserContext("Utilisateur anonyme", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Anonymous" }),
        "support" => new UserContext("Technicien support", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Support" }),
        "manager" => new UserContext("Manager", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Support", "Manager" }),
        "admin" => new UserContext("Administrateur", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Support", "Manager", "Admin" }),
        _ => new UserContext("Utilisateur inconnu", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Anonymous" })
    };
}

public sealed record ToolPermission(
    string Name,
    string Description,
    Func<UserContext, bool> IsAllowed,
    Func<UserContext, string, string> Execute)
{
    public string InvokeWithServerCheck(UserContext user, string input)
    {
        // Cette vérification protège la tool même si elle est appelée par erreur ailleurs.
        if (!IsAllowed(user))
        {
            throw new UnauthorizedAccessException($"Le tool {Name} n'est pas autorisée pour {user.DisplayName}.");
        }

        return Execute(user, input);
    }
}

public sealed record AgentTool(
    string Name,
    string Description,
    Func<UserContext, string, string> Execute);

public static class ToolCatalogFactory
{
    private static readonly IReadOnlyList<ToolPermission> AllTools = new List<ToolPermission>
    {
        new("SearchTicket", "Rechercher un ticket public", _ => true,
            (_, input) => $"Recherche simulée pour : {ExtractTicketId(input)}"),

        new("ReadCustomerFile", "Lire le dossier client associé", user => user.IsInRole("Support"),
            (_, input) => $"Lecture simulée du dossier client lié au ticket {ExtractTicketId(input)}"),

        new("AddTicketNote", "Ajouter une note de support", user => user.IsInRole("Support"),
            (_, input) => $"Note ajoutée au ticket {ExtractTicketId(input)}"),

        new("ExportMonthlyReport", "Exporter un rapport mensuel", user => user.IsInRole("Manager"),
            (_, _) => "Rapport mensuel exporté dans le répertoire sécurisé."),

        new("DeleteTicket", "Supprimer un ticket", user => user.IsInRole("Admin"),
            (_, input) => $"Ticket {ExtractTicketId(input)} supprimé après contrôle serveur."),
    };

    public static IReadOnlyList<AgentTool> CreateToolsFor(UserContext user)
    {
        // Premier verrou : seules les tools autorisées sont données à l'agent.
        return AllTools
            .Where(tool => tool.IsAllowed(user))
            .Select(tool => new AgentTool(
                tool.Name,
                tool.Description,
                (currentUser, input) => tool.InvokeWithServerCheck(currentUser, input)))
            .ToList();
    }

    private static string ExtractTicketId(string input)
    {
        var match = Regex.Match(input, @"\d+");
        return match.Success ? match.Value : "inconnu";
    }
}

public static class NaiveAgentToolSelector
{
    public static AgentTool? SelectTool(string request, IReadOnlyList<AgentTool> visibleTools)
    {
        // Sélection volontairement naïve pour rendre la démo déterministe.
        // Dans une vraie intégration MAF, le LLM choisirait parmi ce même catalogue filtré.
        var normalized = request.ToLowerInvariant();

        if (normalized.Contains("supprime") || normalized.Contains("delete"))
            return visibleTools.FirstOrDefault(t => t.Name == "DeleteTicket");

        if (normalized.Contains("export") || normalized.Contains("rapport"))
            return visibleTools.FirstOrDefault(t => t.Name == "ExportMonthlyReport");

        if (normalized.Contains("note"))
            return visibleTools.FirstOrDefault(t => t.Name == "AddTicketNote");

        if (normalized.Contains("dossier") || normalized.Contains("client"))
            return visibleTools.FirstOrDefault(t => t.Name == "ReadCustomerFile");

        return visibleTools.FirstOrDefault(t => t.Name == "SearchTicket");
    }
}
