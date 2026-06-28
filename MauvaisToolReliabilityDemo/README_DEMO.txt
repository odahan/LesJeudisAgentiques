Démo — MauvaisToolReliabilityDemo

Prérequis
---------
1. Installer .NET 9.
2. Installer Ollama.
3. Télécharger le modèle local :
   ollama pull granite4:3b
4. Vérifier qu'Ollama écoute sur http://localhost:11434.

Lancement
---------
dotnet restore
dotnet run

Scénario de tournage conseillé
------------------------------
1. Lancer l'option 4 pour montrer le contrat des tools.
2. Lancer l'option 1 : catalogue naïf.
   Insister sur le fait que les noms et descriptions sont flous.
3. Lancer l'option 2 : catalogue protégé.
   Montrer les logs console des tools appelés.
4. Lancer l'option 3 : comparaison automatique.
   Expliquer que ce n'est pas un benchmark de modèle, mais une vérification de non-régression du catalogue.

Point de vigilance
------------------
Le comportement exact dépend du modèle local. Si le modèle ne se trompe pas sur un passage, l'exemple reste valable : le point n'est pas de forcer l'erreur, mais de montrer où l'architecture autorise l'erreur et comment la réduire.
