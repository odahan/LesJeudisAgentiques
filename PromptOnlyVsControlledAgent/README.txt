Projet : PromptOnlyVsControlledAgent
Épisode : Quand le prompt ne suffit pas

Objectif
========
Ce projet illustre deux modes de démonstration pour une application .NET 9 utilisant
Microsoft Agent Framework avec Ollama en local et le modèle granite4:3b.

Le but pédagogique n'est pas de montrer qu'un modèle se trompe toujours.
Le but est de montrer qu'une règle métier critique ne doit pas être seulement dans un prompt.

Prérequis
=========
- .NET 9 SDK
- Ollama installé et lancé localement
- Modèle granite4:3b disponible localement

Préparation
===========
ollama pull granite4:3b

Exécution interactive
=====================
dotnet run

Le menu propose :
0 - Exit
1 - Mode naïf
2 - Mode contrôlé

Raccourcis pour le tournage
===========================
dotnet run -- naive
dotnet run -- controlled

Variables d'environnement optionnelles
======================================
OLLAMA_ENDPOINT=http://localhost:11434
OLLAMA_MODEL=granite4:3b

Mode naïf
=========
Le mode naïf utilise un AIAgent MAF avec des instructions en français.
Il appelle RunAsync sans type générique.
L'application affiche simplement la réponse libre du modèle.

Ce mode illustre la mauvaise architecture :
Utilisateur -> Prompt -> Modèle -> Réponse

Mode contrôlé
=============
Le mode contrôlé utilise :
- un AIAgent MAF ;
- un tool MAF sans effet de bord : EvaluateRefundPolicy ;
- RunAsync<RefundDecisionDto> pour obtenir directement un objet typé ;
- RefundDecisionValidator pour appliquer la règle métier en C# ;
- CreateRefundReviewDraft après validation seulement.

Ce mode illustre l'architecture contrôlée :
Utilisateur -> Agent -> Réponse typée -> Validation C# -> Tool applicatif limité

Point important
===============
RunAsync<T> supprime le parsing JSON manuel, mais ne remplace pas la validation métier.
La validation C# reste obligatoire pour toute règle critique.
