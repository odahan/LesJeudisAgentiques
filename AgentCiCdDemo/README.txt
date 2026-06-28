Démo Episode 4 - Tester ses agents en CI/CD
==========================================

Objectif
--------
Montrer qu'un agent MAF peut être testé dans une pipeline CI/CD sans appeler le vrai LLM.

Structure
---------
- src/AgentCiCd.Core : application console .NET 9 et agent MAF.
- tests/AgentCiCd.Tests : tests MSTest avec double déterministe.
- .github/workflows/ci.yml : pipeline CI minimale.

Pré-requis pour l'exécution réelle
----------------------------------
1. Installer le SDK .NET 9.
2. Installer et lancer Ollama.
3. Installer le modèle local : ollama pull granite4:3b

Commandes utiles
----------------
dotnet restore
dotnet build --configuration Release
dotnet run --project src/AgentCiCd.Core
dotnet test --configuration Release

Point clé pour la vidéo
-----------------------
L'option console qui appelle Ollama sert uniquement à prouver que l'agent réel existe.
La CI/CD ne l'utilise pas. Les tests utilisent DeterministicChatClient, un faux IChatClient stable, rapide et sans dépendance réseau.
