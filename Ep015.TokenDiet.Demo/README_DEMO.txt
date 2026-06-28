Épisode 15 - Démo seule corrigée
Mettez vos tokens au régime ! - Coût, latence, entrées volumineuses

Contenu
-------
Cette archive contient uniquement l'application console de démonstration.
Elle ne contient pas le PowerPoint, le script voix off, la vignette, ni les autres éléments éditoriaux de l'épisode.

Corrections appliquées
----------------------
1. La réponse du modèle reste en texte brut : pas de JSON, pas de désérialisation vers un type métier.
2. Correction MAF : les instructions système sont passées par ChatClientAgentOptions.ChatOptions.Instructions.
3. Correction de la réduction : le cas réduit utilise désormais un filtrage strict par lignes métier utiles.
   L'ancienne réduction par mots-clés était trop permissive, car les notes parasites contenaient elles-mêmes
   des mots comme "décision", "production" ou "facturation".
4. Chaque appel crée un agent neuf afin d'éviter toute ambiguïté liée à un historique conversationnel interne.
5. L'application affiche séparément :
   - le volume du contexte ;
   - le volume du prompt complet ;
   - la FinishReason retournée par MAF ;
   - le chemin du prompt réellement envoyé.
6. Les prompts envoyés sont sauvegardés dans le dossier Sorties à l'exécution :
   - Sorties/prompt_brut.txt
   - Sorties/prompt_reduit.txt

Déroulement inchangé
--------------------
0 - Quitter
1 - Cas brut : envoyer tout le dossier au modèle
2 - Cas réduit : envoyer seulement le contexte utile
3 - Comparaison complète : brut puis réduit

Pré-requis
----------
- .NET 9 SDK
- Ollama lancé localement
- Modèle local disponible : granite4:3b
- Contexte Ollama conseillé pour cette démo : 16384

Commandes
---------
ollama pull granite4:3b

dotnet restore
dotnet run

Configuration optionnelle
-------------------------
Windows PowerShell :

$env:OLLAMA_URL="http://localhost:11434"
$env:OLLAMA_MODEL="granite4:3b"
dotnet run

Vérification Ollama
-------------------
Pendant que le modèle est chargé :

ollama ps

La colonne CONTEXT devrait afficher 16384 pour le tournage de cette démo.

Principe de démonstration
-------------------------
Le cas 1 envoie volontairement un dossier volumineux au modèle.
Le cas 2 réduit le contexte avant l'appel LLM.
La comparaison doit maintenant montrer un écart net de volume entre les deux options.

Point de discours conseillé
---------------------------
Le message n'est pas seulement : « moins de tokens coûte moins cher ».
Le vrai message architectural est : « l'application doit préparer un contexte utile au lieu de jeter tout le dossier dans le LLM ».
