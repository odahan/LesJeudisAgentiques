Épisode 2 - Agent IA ou simple code ?
=====================================

Contenu
-------
Ce projet console .NET 9 remplace les deux exemples séparés par une seule démo guidée.
Il montre quatre options :

0 - Quitter
1 - Cas simple : fonction C# déterministe
2 - Cas structuré : workflow explicite
3 - Cas ouvert : agent IA avec Microsoft Agent Framework et Ollama
4 - Dérouler les trois cas pour la vidéo

Pré-requis
----------
1. .NET 9 SDK installé.
2. Ollama installé localement.
3. Modèle local téléchargé :

   ollama pull granite4:3b

4. Serveur Ollama démarré :

   ollama serve

Exécution
---------
Depuis le dossier du projet :

   dotnet restore
   dotnet run

Intention de la démo
--------------------
La démo ne cherche pas à prouver qu'un agent IA peut tout faire.
Elle montre l'inverse : l'agent est un choix d'architecture, pas un réflexe.

- Option 1 : le calcul de remise doit rester du code C#.
- Option 2 : la qualification support peut rester un workflow.
- Option 3 : l'agent devient pertinent pour une réponse ouverte, nuancée et argumentative.
- Option 4 : déroulé complet recommandé pour la vidéo.

Notes de tournage
-----------------
Pour la captation, éviter de commencer par l'option 3.
Commencer par les options 1 et 2 permet de poser le message critique :
le bon logiciel agentique commence souvent par décider où il ne faut PAS mettre d'agent.
