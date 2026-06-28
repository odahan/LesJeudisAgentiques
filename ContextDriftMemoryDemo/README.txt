ContextDriftMemoryDemo
======================

Pré-requis :
1. Installer .NET 9 SDK.
2. Installer Ollama.
3. Télécharger le modèle local : ollama pull granite4:3b
4. Vérifier que le service Ollama écoute sur http://localhost:11434.

Exécution :
    dotnet restore
    dotnet run

Menu conseillé pour le tournage :
1 - Mode naïf : on montre que tout envoyer grossit le contexte et mélange faits, corrections, bruit et contraintes.
2 - Fenêtre glissante : on montre que le prompt devient compact, mais que les faits anciens importants peuvent disparaître.
3 - Résumé : on montre la solution spontanée des développeurs. Elle réduit le volume, mais transforme l'historique en récit non typé et peut affaiblir les corrections ou contraintes.
4 - Mémoire contrôlée : on montre la solution architecturée : prompt système stable, mémoire durable validée, fenêtre récente et question finale.

Remarque :
Le code montre une stratégie de mémoire autour de MAF. L'agent reste un ChatClientAgent MAF connecté à OllamaSharp. La différence importante est dans la politique de contexte côté C# : historique brut, fenêtre récente, résumé narratif ou mémoire structurée.
