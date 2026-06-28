Démonstration — AgentToolHallucinationDemo

Objectif
Montrer qu’un agent peut produire une réponse métier trop affirmative si le résultat de tool n’est pas vérifié par le code.

Prérequis
- .NET 9 SDK
- Ollama lancé localement sur http://localhost:11434
- Modèle : granite4:3b

Commandes
ollama pull granite4:3b
dotnet restore
dotnet run

Menus
0 - Quitter
1 - Mode naïf : le tool retourne du texte libre
2 - Mode protégé : facture introuvable, réponse bloquée
3 - Cas nominal : facture trouvée, réponse formulée

Note de tournage
Le mode naïf n’est pas conçu pour garantir une hallucination à 100 %, car un LLM reste probabiliste. Il sert à montrer une architecture fragile : le code ne valide pas le résultat du tool avant de laisser l’agent répondre. Le mode protégé montre le pattern réellement intéressant : pas de preuve, pas de conclusion métier.
