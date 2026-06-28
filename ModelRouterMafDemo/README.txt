Démo épisode 16 — Routeur de modèles avec MAF — version corrigée avec contrat renforcé

Prérequis :
- .NET 9 SDK
- Ollama lancé en local
- Modèles installés :
  ollama pull granite4:3b
  ollama pull mistral:latest
  ollama pull qwen3.5:latest

Exécution :
  dotnet run

Scénario de tournage :
1 - Démonstration complète : montre mistral:latest pour le cas facile et qwen3.5:latest pour le cas difficile.
2 - Stratégie naïve : illustre le gaspillage lorsque tout part vers qwen3.5:latest.
3 - Cas sensible : montre que le routeur escalade au lieu d'utiliser un modèle plus puissant.

Corrections incluses :
- Le routeur C# reprend la main si le triage sous-estime une demande complexe.
- Tous les appels RunAsync<T> récupèrent explicitement la propriété Result.
- Le contrat RoutedAnswer remplace le champ trop vague PointsCles par :
  DiagnosticProbable, Risques, VerificationsPrioritaires, Recommandation et Limite.
- Le modèle difficile qwen3.5:latest reçoit un prompt anti-Markdown et anti-verbosité.
- Le rendu console nettoie les traces Markdown, limite les listes et évite les champs vides visibles.
