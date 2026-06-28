# LesJeudis-CodeSamples

This repository contains the code samples used in the YouTube playlist "Les Jeudis Agentiques":

https://www.youtube.com/playlist?list=PLTF7aJKsW_k0

These videos will be released, or will already have been released depending on when this document is read, between Thursday, August 20, 2026 and Thursday, January 7, 2027, every Thursday at 11:30. No video will be published on Thursday, October 29, 2026, Thursday, December 24, 2026, or Thursday, December 31, 2026.

The global solution is available in `LesJeudis-CodeSamples.sln`.

## License And Copyright

All samples are copyright Olivier Dahan 2026.

Please read `LICENCE.EN.MD` and `LICENCE.MD` before any use. The license is restrictive: use is limited to private educational purposes unless prior written permission has been granted.

## Included Projects

| Project | Description |
| --- | --- |
| `AgentCiCd.Core` | Demonstrates a structured support agent for CI/CD: real execution is possible with Ollama, while the application logic is designed to be testable without depending on an LLM. |
| `AgentCiCd.Tests` | Deterministic tests for the CI/CD agent using an AI client double, validating contracts, business policies, and safeguards without calling the model in the pipeline. |
| `AgenticPocToProd` | Shows the path from an agentic POC to a production-ready approach: typed contracts, validation, security, permissions, tests, audit, data quality, resilience, routing, and evaluation. |
| `AgentOuSimpleCode.Episode02` | Compares plain C# code, deterministic workflows, and AI agents, showing that an agent is relevant only when the need is open-ended, ambiguous, or conversational. |
| `AgentToolHallucinationDemo` | Illustrates the risk of hallucinated tool results, then corrects it with typed results verified by code before any business answer is produced. |
| `AuditTrailAgentique` | Implements an agentic audit trail in SQLite to keep inputs, decisions, tool calls, and important execution events. |
| `ContextDriftMemoryDemo` | Compares context policies for long conversations: full history, sliding window, summary, and controlled memory based on durable facts. |
| `DisqueRaye.AgentDemo` | Demonstrates the "broken record" syndrome: an agent may repeat the same tool call without progress, hence the need for a deterministic safeguard. |
| `EP015.Demo.TokensRegime` | Compares a large raw prompt with a reduced context, measuring approximate tokens, prompt size, and impact on the model call. |
| `Episode011.ModeDegrade` | Demonstrates degraded modes: nominal AI behavior, timeout, unavailable model, invalid structured output, and deterministic fallback. |
| `Episode03PromptInjection` | Demonstrates indirect prompt injection with a naive agent, then partial separation of untrusted data through spotlighting and Base64 encoding. |
| `Episode03PromptInjectionDeuxCouches` | Shows a two-layer defense architecture: analysis of an untrusted document without sensitive tools, sanitized typed output, then an application policy before execution. |
| `MafPromptJudgeDemo` | Evaluates prompts with a test suite, reproducible simulation, and comparison of prompt versions using an AI judge. |
| `MauvaisToolReliabilityDemo` | Demonstrates tool-calling reliability: ambiguous naive catalog versus protected catalog, explicit names, preconditions, and code-side validation. |
| `ModelRouterMafDemo` | Implements a model router with MAF: triage by a small model, application-side selection of the right model, human escalation for sensitive cases, and typed answers. |
| `PromptOnlyVsControlledAgent` | Compares a decision relying only on the prompt with a controlled agent using typed output, C# validation, and an application tool called only after validation. |
| `PromptProfilesDemo` | Externalizes prompts into configured, named, and versioned profiles, in contrast with hardcoded application instructions. |
| `RagCorpusDemo` | Demonstrates that RAG does not fix a poor corpus: comparison between raw corpus, filtered corpus, and deterministic document-quality audit. |
| `RagMetierDemo` | Business-oriented RAG pipeline showing that vector top-k is not enough: business filters, structured data, lexical/vector search, reranking, and controlled refusal. |
| `RbacToolFilteringDemo` | RBAC filtering of tools exposed to the agent according to user permissions, with a second server-side authorization check at execution time. |

## Contact

Olivier Dahan, odahan@e-naxos.com

YouTube channel: https://www.youtube.com/@e-naxosConsulting
