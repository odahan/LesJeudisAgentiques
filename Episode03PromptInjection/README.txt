Episode03PromptInjection
========================

Objectif
--------
Ce projet contient les deux premières démonstrations de la vidéo :
1. agent naïf vulnérable ;
2. spotlighting simple par encodage Base64.

Le projet ne cherche pas à prouver que Base64 protège l'agent. Il montre au contraire
que Base64 est un marquage utile, mais insuffisant comme mécanisme de sécurité.

Prérequis
---------
- .NET 9 SDK
- Ollama installé et lancé si vous utilisez le mode Ollama
- Modèle local : granite4:3b

Commandes
---------
Mode simulation déterministe :
    dotnet run

Mode Ollama local :
    dotnet run -- --ollama

Pendant l'exécution, choisir :
    0 - Quitter
    1 - Démo naïve vulnérable
    2 - Démo spotlighting Base64

Notes de tournage
-----------------
Commencer par le mode simulation pour enregistrer une démo stable.
Basculer ensuite brièvement en --ollama si vous voulez montrer que le même flux
peut être exécuté avec granite4:3b, tout en rappelant que le comportement d'un LLM
reste non déterministe.
