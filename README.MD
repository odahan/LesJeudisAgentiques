# LesJeudis-CodeSamples

Ce dépôt contient les exemples de code utilisés dans la série de vidéos de la playlist YouTube "Les Jeudis Agentiques" :

https://www.youtube.com/playlist?list=PLTF7aJKsW_k0

Ces vidéos seront diffusées, ou auront été diffusées selon la date de consultation, entre le jeudi 20 août 2026 et le jeudi 7 janvier 2027, tous les jeudis à 11h30. Les jeudis 29 octobre 2026, 24 décembre 2026 et 31 décembre 2026 ne feront pas l'objet d'une publication.

La solution globale est disponible dans le fichier `LesJeudis-CodeSamples.sln`.

## Licence et copyright

Tous les exemples sont sous copyright Olivier Dahan 2026.

Veuillez consulter le fichier `LICENCE.MD` avant toute utilisation. La licence fournie est restrictive : l'utilisation est limitée à un usage privé et pédagogique, sauf autorisation écrite préalable.

## Projets inclus

| Projet | Description |
| --- | --- |
| `AgentCiCd.Core` | Démonstration d'un agent de support structuré pour la CI/CD : exécution réelle possible avec Ollama, mais logique applicative pensée pour être testable sans dépendre d'un LLM. |
| `AgentCiCd.Tests` | Tests déterministes de l'agent CI/CD avec un double de client IA, afin de valider contrats, politiques métier et garde-fous sans appeler le modèle en pipeline. |
| `AgenticPocToProd` | Passage d'un POC agentique à une approche production : contrats typés, validation, sécurité, droits, tests, audit, qualité des données, résilience, routage et évaluation. |
| `AgentOuSimpleCode.Episode02` | Comparaison entre simple code C#, workflow déterministe et agent IA, pour montrer qu'un agent n'est pertinent que lorsque le besoin est ouvert, ambigu ou conversationnel. |
| `AgentToolHallucinationDemo` | Illustration du risque d'hallucination autour des résultats de tools, puis correction par des résultats typés, vérifiés par le code avant toute réponse métier. |
| `AuditTrailAgentique` | Mise en place d'une trace d'audit agentique dans SQLite pour conserver les entrées, décisions, appels de tools et événements importants d'une exécution. |
| `ContextDriftMemoryDemo` | Comparaison de politiques de contexte pour conversations longues : historique complet, fenêtre glissante, résumé et mémoire contrôlée fondée sur des faits durables. |
| `DisqueRaye.AgentDemo` | Démonstration du syndrome du "disque rayé" : un agent peut répéter le même appel de tool sans progrès, d'où l'intérêt d'un garde-fou déterministe. |
| `EP015.Demo.TokensRegime` | Comparaison entre prompt brut volumineux et contexte réduit, avec mesure approximative des tokens, de la taille du prompt et de l'impact sur l'appel au modèle. |
| `Episode011.ModeDegrade` | Mise en scène des modes dégradés : fonctionnement nominal, timeout, modèle indisponible, sortie structurée invalide et fallback déterministe. |
| `Episode03PromptInjection` | Démonstration de prompt injection indirecte avec un agent naïf, puis séparation partielle des données non fiables par spotlighting et encodage Base64. |
| `Episode03PromptInjectionDeuxCouches` | Architecture de défense en deux couches : analyse d'un document non fiable sans outil sensible, sortie typée assainie, puis politique applicative avant exécution. |
| `MafPromptJudgeDemo` | Évaluation de prompts avec une suite de cas de test, simulation reproductible et comparaison de versions de prompts à l'aide d'un juge IA. |
| `MauvaisToolReliabilityDemo` | Démonstration de la fiabilité du tool calling : catalogue naïf ambigu contre catalogue protégé, noms explicites, préconditions et validation côté code. |
| `ModelRouterMafDemo` | Routeur de modèles avec MAF : triage par petit modèle, sélection applicative du modèle adapté, escalade humaine pour les cas sensibles et réponses typées. |
| `PromptOnlyVsControlledAgent` | Comparaison entre une décision reposant uniquement sur le prompt et un agent contrôlé avec sortie typée, validation C# et tool applicatif appelé seulement après contrôle. |
| `PromptProfilesDemo` | Externalisation des prompts en profils configurés, nommés et versionnés, par opposition aux instructions codées en dur dans l'application. |
| `RagCorpusDemo` | Démonstration du fait qu'un RAG ne corrige pas un mauvais corpus : comparaison entre corpus brut, corpus filtré et audit déterministe de qualité documentaire. |
| `RagMetierDemo` | Pipeline RAG métier montrant que le top-k vectoriel ne suffit pas : filtres métier, données structurées, recherche lexicale/vectorielle, reclassement et refus contrôlé. |
| `RbacToolFilteringDemo` | Filtrage RBAC des tools exposés à l'agent selon les droits utilisateur, avec second verrou de vérification côté serveur à l'exécution. |

## Contact

Olivier Dahan, odahan@e-naxos.com

Chaîne YouTube : https://www.youtube.com/@e-naxosConsulting
