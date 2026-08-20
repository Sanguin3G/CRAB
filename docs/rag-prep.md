# Day 7 RAG Preparation

Status: prep only. This document locks decisions and records unknowns for the
actual Day 7 implementation. It does not add a knowledge schema, chunker,
embedding service, ingestion path, retrieval query, agent tool, grounding, or
citation UI.

## Baseline inventory

`vectorstore/knowledge-base/` contains only `README.md`. It is a placeholder
that requests approved, non-sensitive source material; there are no product
documents, policy documents, email samples, call scripts, or other knowledge
sources to chunk or embed.

This collection is synthetic/demo-safe but cannot currently support the target
scenario:

```text
Nguyễn Văn An -> insurance opportunity -> product suitability question
```

The missing content is approved product and policy/process knowledge for the
insurance offering and its suitability criteria. CRAB must not invent that
content or present similarity as suitability. The gap must be filled with
approved synthetic/demo-safe material before a grounded demo can pass.

## Current package baseline

The API currently targets .NET 10 and has these relevant resolved packages:

| Package | Resolved version | Prep decision |
|---|---:|---|
| `Microsoft.EntityFrameworkCore` | 10.0.10 | Keep |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.3 | Keep |
| `Google.GenAI` | 1.18.0 | Keep; use its embedding API when implementation starts |
| `Microsoft.Extensions.AI` | 10.9.0 | Keep for the existing chat adapter |
| `Microsoft.Agents.AI` | 1.17.0 | Keep for agent/session/tool orchestration |
| `Pgvector.EntityFrameworkCore` | not installed | Add `0.3.0` in the Day 7 feature commit if EF storage is used |

The official pgvector .NET README says the current
`Pgvector.EntityFrameworkCore` package supports EF Core 9 and 10. It documents
`UseNpgsql(connectionString, options => options.UseVector())` and
`HasPostgresExtension("vector")`. If CRAB later supplies a custom
`NpgsqlDataSource`, the data-source builder must also call `UseVector()` before
`Build()`; the EF options call remains required. No pgvector package was added
during prep.

References:

- [pgvector-dotnet EF Core guidance](https://github.com/pgvector/pgvector-dotnet#entity-framework-core)
- [Pgvector.EntityFrameworkCore 0.3.0](https://www.nuget.org/packages/Pgvector.EntityFrameworkCore/)
- [Google Gen AI .NET SDK](https://github.com/googleapis/dotnet-genai/)
- [Microsoft Agent Framework overview](https://learn.microsoft.com/en-us/agent-framework/overview/)

## Embedding decision

Use the stable Gemini API model `gemini-embedding-2` with output dimension
`768`. The official Gemini embeddings documentation recommends 768, 1536, or
3072 dimensions; 768 is the selected Day 7 storage shape. The model is not a
user-selectable generation profile: Economy/Demo remain chat-generation
profiles only.

The installed `Google.GenAI` 1.18.0 package exposes:

- `Models.EmbedContentAsync` overloads for text, content, and content lists;
- `EmbedContentConfig.OutputDimensionality`, `TaskType`, and `Title`;
- a `CancellationToken` on the async request;
- an experimental embeddings batch-job API;
- `GoogleGenAIEmbeddingGenerator.GenerateAsync` through
  `Microsoft.Extensions.AI`.

The implementation must verify the exact task-type and batch behavior against
the installed package before choosing between the raw Google API and the
`IEmbeddingGenerator` adapter. Prefer the smallest API that supports distinct
document/query task types, cancellation, deterministic tests, and the planned
ingestion volume. Do not copy an older embedding example mechanically.

References:

- [Gemini embeddings](https://ai.google.dev/gemini-api/docs/embeddings)
- [Gemini model catalog](https://ai.google.dev/gemini-api/docs/models)

## Planned boundary

```text
INGESTION
document -> chunk -> metadata -> Gemini embedding -> pgvector

RETRIEVAL
question -> query embedding -> vector similarity -> top-K chunks
          -> relevance policy -> source metadata

GENERATION
CRM facts + retrieved knowledge -> Agent Framework
             -> grounded answer + sources
```

CRAB owns `KnowledgeDocument`/`KnowledgeChunk` metadata, chunking, ingestion,
retrieval, top-K, filters, relevance policy, source mapping, and grounding
rules. Libraries own vector datatype plumbing, provider calls, and generic
Agent Framework orchestration.

The source-of-truth rules are fixed:

- CRM is the source of current customer and opportunity facts.
- RAG is the source of approved product, policy, and process knowledge.
- The Agent selects tools, combines evidence, and explains the result.
- Conversation context stores active entity references only.
- Retrieved chunks are not persisted in `CrmConversationContext`.
- A similarity score is not a business suitability decision.

## Design-only domain shape

The likely shape is intentionally recorded without creating classes:

```text
KnowledgeDocument
  Id, SourceKey, Title, Category?, ProductCode?, SourceReference, ContentHash

KnowledgeChunk
  Id, DocumentId, ChunkIndex, Content, metadata, Embedding vector(768)

KnowledgeSearchResult
  ChunkId, Content, SourceTitle, SourceReference, ProductCode?, Category?,
  Distance/Similarity
```

## Initial policy questions

Day 7 should start with simple, deterministic policies:

- heading-aware splitting where headings exist;
- paragraph/section boundaries before any hard size cut;
- bounded chunks with modest overlap only when a boundary requires it;
- deterministic source and chunk ordering;
- source metadata copied to every chunk;
- no tokenizer dependency until real source sizes require one.

Questions to answer with the real KB include the target chunk size, whether
tables must remain intact, how product codes are normalized, and which source
references are approved for display.

## Initial retrieval policy

- exact pgvector nearest-neighbor search;
- cosine distance is the initial semantic metric;
- initial top-K around 4–5;
- no HNSW or IVFFlat index initially;
- choose a relevance threshold empirically during real retrieval tests;
- add metadata filters only when the demo proves they improve precision.

No production query or index is part of this prep.

## Testing strategy

Automated Day 7 tests should use deterministic fake embeddings and no Gemini
quota. They should cover deterministic chunking, ingestion idempotency,
retrieval ranking, metadata/source preservation, and unsupported/no-evidence
behavior. A manual gate should use real `gemini-embedding-2` plus Docker
pgvector.

## Target scenarios

The main scenario is:

```text
RM: Cho tôi xem Nguyễn Văn An.
  -> CRM customer facts
RM: Anh ấy có cơ hội nào?
  -> CRM opportunities
RM: Cơ hội bảo hiểm đó phù hợp không?
  -> CRM facts + approved insurance/product/policy knowledge
  -> grounded Vietnamese answer with source metadata
```

An unsupported product/policy question must produce an explicit lack of
available evidence rather than an invented answer.

## Unresolved before implementation

- approved demo-safe insurance/product/policy source material is missing;
- actual Gemini account/model access for `gemini-embedding-2` must be verified;
- choose raw `EmbedContentAsync` versus `IEmbeddingGenerator` after a tiny
  compile-time/API spike;
- confirm task types for document and query embeddings;
- decide exact chunk limits and source-display format from real KB files;
- add `Pgvector.EntityFrameworkCore` only with the Day 7 knowledge feature,
  not in this prep.
