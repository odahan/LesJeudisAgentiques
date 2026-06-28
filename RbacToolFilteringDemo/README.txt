RbacToolFilteringDemo

Projet de démonstration CLI .NET 9 pour l'épisode “Filtrer les tools selon les droits”.

Objectif
Montrer le filtrage RBAC d'un catalogue de tools sans dépendre d'un appel LLM pendant le tournage.

Commandes

dotnet run -- anonymous "Supprime le ticket 42"
dotnet run -- support "Ajoute une note au ticket 42"
dotnet run -- support "Supprime le ticket 42"
dotnet run -- admin "Supprime le ticket 42"

Principe
- Le catalogue visible par l'agent dépend du rôle utilisateur.
- Le choix simulé de l'agent ne peut sélectionner que les tools visibles.
- Chaque tool vérifie encore les droits à l'exécution.

Extension LLM
Si un LLM est branché pour une variante ultérieure, utiliser Ollama local avec le modèle granite4:3b conformément aux règles du projet.
