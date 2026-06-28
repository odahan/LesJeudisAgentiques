Demo AuditTrailAgentique

Prerequis :
- .NET 9 SDK
- Ollama lance localement
- Modele : ollama pull granite4:3b

Execution :
1. Ouvrir ce dossier dans Visual Studio ou VS Code.
2. Restaurer les packages NuGet.
3. Lancer : dotnet run
4. Utiliser le menu :
   1 - mode naif
   2 - mode audite
   3 - afficher les evenements d audit

Notes :
- Le projet utilise Microsoft Agent Framework, OllamaSharp et SQLite.
- Les prompts et commentaires sont en francais.
- La demo contient une sortie de secours deterministe pour securiser le tournage si Ollama est indisponible ou si le modele local ne respecte pas parfaitement la sortie structuree.
