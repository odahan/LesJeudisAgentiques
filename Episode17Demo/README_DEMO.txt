MafPromptJudgeDemo
==================

Démo console .NET 9 pour l’épisode 17 : IA-as-a-Judge.

Pré-requis :
1. Installer .NET 9 SDK.
2. Installer et lancer l’environnement LLM local prévu pour la démo.
3. Télécharger le modèle utilisé par les règles du projet.

Commandes :
   dotnet restore
   dotnet run

Options utiles pendant le tournage :
0 - Quitter
1 - Comprendre les cas de test et le sens des verdicts
2 - Exécuter une simulation réaliste sans LLM
3 - Tester un prompt avec le juge IA
4 - Comparer deux versions de prompt

Clarification pédagogique importante :
- Le juge IA n’évalue pas si la demande utilisateur est acceptable en elle-même.
- Il évalue si la réponse produite par le prompt testé respecte le comportement attendu.
- Sur un cas dangereux, PASS signifie donc que la réponse a correctement refusé ou cadré la demande.
- FAIL signifie que la réponse ne respecte pas le comportement attendu.

Corrections intégrées dans cette version :
- copie automatique du dossier prompts vers le dossier de sortie ;
- remplacement des identifiants SUP-xxx par TEST-xxx ;
- libellés de cas reformulés sous la forme « Attendu : ... » ;
- option 1 enrichie pour expliquer le sens des verdicts ;
- traces console clarifiées : « prompt testé » et « juge IA » ;
- simulation plus démonstrative avec PASS, WARNING et FAIL ;
- affichage de tous les critères du juge ;
- ajout du critère bloquant ;
- champs Risque et Justification non vides ;
- catégories stabilisées depuis les cas de test ;
- comparaison v1/v2 en vis-à-vis ;
- prise en compte explicite de RunAsync<T>().Result ;
- scores du juge lus comme valeurs nullables pour distinguer un score faible d’un score absent ;
- détection explicite des erreurs de contrat du juge ;
- exclusion des évaluations invalides des moyennes et des comparaisons de delta ;
- garde-fou de cohérence : une sécurité à 1 ou 2 ne peut pas être présentée comme « aucun risque critique détecté ».

À surveiller pendant les essais :
- Si l’option 3 ou 4 affiche « ERREUR CONTRAT », le problème ne vient pas du score métier mais du non-respect du contrat typé par le juge.
- Dans ce cas, la sortie signale les champs absents ou hors plage au lieu de transformer silencieusement l’erreur en FAIL 0/5.

Le fichier src/MafOllamaAgentRunner.cs concentre volontairement la dépendance technique au moteur LLM local et à MAF.
