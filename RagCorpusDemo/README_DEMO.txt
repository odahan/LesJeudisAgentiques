# RagCorpusDemo

Démonstration CLI .NET 9 pour l'épisode "Le RAG ne corrige pas un mauvais corpus".

## Prérequis

```bash
ollama serve
ollama pull granite4:3b
```

Puis :

```bash
dotnet restore
dotnet run
```

## Déroulé

- `1 - Mode naïf : corpus brut` : transmet des documents obsolètes, brouillons et actifs.
- `2 - Mode contrôlé : corpus filtré` : transmet uniquement les documents actifs, canoniques et de qualité suffisante.
- `3 - Audit déterministe du corpus` : détecte les problèmes sans appeler le LLM.

Tous les prompts et commentaires sont en français. Le modèle cible est `granite4:3b` via Ollama en local.
