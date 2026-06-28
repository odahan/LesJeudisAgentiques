Episode03PromptInjectionDeuxCouches
===================================

Objectif
--------
Ce projet contient la troisième démonstration de la vidéo : l'approche en deux couches.

Architecture démontrée
----------------------
1. Un agent d'analyse lit le document externe sans aucun outil sensible.
2. Il produit une sortie typée : faits utiles, instructions suspectes, niveau de risque.
3. L'agent principal traite uniquement cette sortie structurée.
4. Une politique applicative décide si un outil peut être exécuté.

Commandes
---------
Mode simulation déterministe :
    dotnet run

Mode Ollama local :
    dotnet run -- --ollama

Prérequis Ollama
----------------
    ollama pull granite4:3b
    ollama serve

Point important
---------------
La sécurité ne repose pas sur le fait que le modèle a "bien compris" le prompt.
Elle repose sur l'isolation, le typage de la sortie et la politique applicative.
