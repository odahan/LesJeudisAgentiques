RagMetierDemo
=============

Démonstration .NET 9 CLI pour l'épisode "RAG métier : vectoriser ne suffit pas".

Pré-requis :
- .NET 9 SDK.
- Ollama lancé localement.
- Modèle granite4:3b installé : ollama pull granite4:3b.

Commandes :
- dotnet restore
- dotnet run

Ce que montre la démo :
- Un top-k vectoriel naïf ne constitue pas un contexte métier fiable.
- Les filtres métier excluent les sources non applicables avant l'appel au LLM.
- Le pipeline combine lexical, sémantique, donnée structurée, fusion et re-ranking.
- Les questions hors corpus ou insuffisamment documentées doivent produire un refus.

Note :
La recherche vectorielle est simulée afin de garder une démo locale, stable et pédagogique. Dans une application réelle, l'étape dense/sparse et les filtres de payload peuvent être portés par Qdrant ou par un autre moteur de recherche hybride.
