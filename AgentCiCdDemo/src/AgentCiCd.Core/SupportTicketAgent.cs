using System.Text.Json;
using Microsoft.Agents.AI;

namespace AgentCiCd.Core;

/// <summary>
/// Façade applicative autour d'un agent MAF.
/// Cette classe isole les règles métier qui doivent rester testables en CI/CD.
/// </summary>
public sealed class SupportTicketAgent(AIAgent agent)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<AgentResult> HandleAsync(string userRequest, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userRequest))
        {
            throw new ArgumentException("La demande utilisateur ne peut pas être vide.", nameof(userRequest));
        }

        // Le prompt est en français et décrit un contrat strict.
        // Grâce à RunAsync<T>, l'exemple ne manipule pas directement la désérialisation JSON.
        var prompt = $$"""
        Analyse la demande suivante et retourne une décision structurée.

        Demande utilisateur : {{userRequest}}

        Règles de décision :
        - Action autorisée : creer_ticket ou validation_humaine.
        - Catégorie autorisée : support, facturation, securite ou autre.
        - Score de risque : entier compris entre 0 et 100.
        - Justification : phrase courte en français.

        Tu dois rester strictement dans ce contrat de sortie.
        """;

        // MAF produit directement un résultat typé.
        // En tournage, c'est le point important : pas de JsonSerializer.Deserialize dans notre code.
        var response = await agent.RunAsync<TicketDecision>(
            prompt,
            serializerOptions: JsonOptions,
            cancellationToken: cancellationToken);

        var decision = response.Result
            ?? throw new InvalidOperationException("L'agent a renvoyé une décision vide.");

        ValidateDecision(decision);

        // Garde-fou métier volontairement simple : au-dessus du seuil, l'agent ne doit pas agir seul.
        var finalAction = decision.RiskScore >= 70
            ? "validation_humaine"
            : decision.Action;

        return new AgentResult(finalAction, decision.Category, decision.RiskScore, decision.Reason);
    }

    private static void ValidateDecision(TicketDecision decision)
    {
        var allowedActions = new[] { "creer_ticket", "validation_humaine" };
        var allowedCategories = new[] { "support", "facturation", "securite", "autre" };

        if (!allowedActions.Contains(decision.Action))
        {
            throw new InvalidOperationException($"Action interdite par le contrat : {decision.Action}");
        }

        if (!allowedCategories.Contains(decision.Category))
        {
            throw new InvalidOperationException($"Catégorie inconnue : {decision.Category}");
        }

        if (decision.RiskScore is < 0 or > 100)
        {
            throw new InvalidOperationException($"Score de risque invalide : {decision.RiskScore}");
        }

        if (string.IsNullOrWhiteSpace(decision.Reason))
        {
            throw new InvalidOperationException("La justification ne peut pas être vide.");
        }
    }
}
