EPISODE 011 - Mode dégradé

Pré-requis
- .NET 9 SDK
- Ollama démarré localement
- Modèle : ollama pull granite4:3b

Commandes
dotnet restore
dotnet run

Objectif de la démo
Montrer qu'un appel MAF peut être encapsulé dans une façade de résilience.
Le chemin nominal utilise Ollama + granite4:3b.
Les scénarios simulés permettent de montrer le fallback sans provoquer une vraie panne système.

Correction appliquée
Le cas 1 utilise désormais un timeout nominal de 60 secondes.
Le cas 2 conserve un timeout court de 2 secondes afin de démontrer la bascule contrôlée.
Cette séparation évite de transformer un simple chargement lent du modèle local en fausse panne.

Point pédagogique
Le fallback n'est pas une IA de secours. C'est un traitement déterministe limité, explicite et observable.
