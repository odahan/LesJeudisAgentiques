PromptProfilesDemo

Objectif
Comparer un agent dont les instructions sont codées en dur et un agent dont les instructions sont chargées via la configuration .NET.

Pré-requis
- .NET 9 SDK.
- Moteur LLM local actif.
- Modèle indiqué dans appsettings.json disponible.

Lancement
dotnet restore
dotnet run

Menu
0 - Quitter
1 - Agent avec prompt en dur
2 - Agent avec prompt chargé depuis configuration
3 - Choisir le profil de prompt configuré
4 - Afficher le profil de prompt courant

Profils disponibles dans appsettings.json
- triage-prudent
- triage-synthetique

Correction apportée
La première version de la démo contenait bien deux profils dans appsettings.json, mais le menu ne permettait pas de basculer explicitement de l'un à l'autre pendant la démonstration.
La version corrigée ajoute une entrée de menu dédiée au choix du profil courant.

Message à montrer pendant le tournage
La logique applicative ne dépend plus d'une grande chaîne cachée dans une classe. Le code hôte sait quel profil est chargé, peut l'afficher, le tracer, et peut basculer entre deux profils nommés sans modifier la classe de l'agent.
