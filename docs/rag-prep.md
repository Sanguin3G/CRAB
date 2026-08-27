# Day 7 RAG Preparation and Implementation Record

Status: completed for the Day 7 demo scope. The baseline sections below are
historical preparation notes; the implementation and verification record is
included after them. The knowledge pack is synthetic demo content and is not
real Bank A policy.

## Baseline inventory before implementation

Before implementation, `vectorstore/knowledge-base/` contained only
`README.md`. It was a placeholder requesting approved, non-sensitive source
material; there were no product documents, policy documents, email samples,
call scripts, or other knowledge sources to chunk or embed.

That empty collection could not support the target scenario:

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
| `Pgvector.EntityFrameworkCore` | 0.3.0 | Use for EF vector persistence |

The official pgvector .NET README says the current
`Pgvector.EntityFrameworkCore` package supports EF Core 9 and 10. It documents
`UseNpgsql(connectionString, options => options.UseVector())` and
`HasPostgresExtension("vector")`. If CRAB later supplies a custom
`NpgsqlDataSource`, the data-source builder must also call `UseVector()` before
`Build()`; the EF options call remains required. CRAB now registers both sides
because it constructs one shared custom data source.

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
- `EmbedContentConfig.OutputDimensionality` and cancellation support;
- a `CancellationToken` on the async request;
- an experimental embeddings batch-job API;
- `GoogleGenAIEmbeddingGenerator.GenerateAsync` through
  `Microsoft.Extensions.AI`.

For the current `gemini-embedding-2` API, the implementation uses the
document/query textual prefixes documented by Gemini rather than deprecated
task-type request properties. It uses the raw API behind one thin service so
the prefixes, output dimensionality, cancellation, and deterministic tests are
explicit. One chunk is embedded per request for this small corpus.

References:

- [Gemini embeddings](https://ai.google.dev/gemini-api/docs/embeddings)
- [Gemini model catalog](https://ai.google.dev/gemini-api/docs/models)

## Implemented pipeline boundary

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

## Actual Day 7 implementation

### Knowledge pack

The manifest contains four Markdown sources, all explicitly labeled
`Synthetic demo knowledge for CRAB — not real Bank A policy.`:

- `products/insurance-protection-demo.md` — synthetic insurance product
  features and criteria tied only to fields CRAB actually has;
- `guidance/insurance-suitability-guidance.md` — synthetic RM guidance for
  separating CRM facts from missing suitability attributes;
- `products/term-deposit-demo.md` — synthetic term-deposit renewal guidance;
- `guidance/rm-consulting-guidance.md` — general synthetic consultation
  boundary guidance.

The manifest supplies stable `sourceKey`, path, title, category, product code,
and version metadata. No real Bank A product or policy was represented.

### Storage and embedding

`Pgvector.EntityFrameworkCore` 0.3.0 is installed. The shared custom
`NpgsqlDataSourceBuilder` calls `UseVector()` before `Build()`, and EF calls
`UseNpgsql(dataSource, options => options.UseVector())`. The model declares the
`vector` extension and maps `KnowledgeChunkEntity.Embedding` to `vector(768)`.

Migration: `20260820040838_Day7KnowledgePersistence`.

Tables:

- `knowledge_documents`: source identity, metadata, SHA-256 content hash,
  embedding model/dimensions, and timestamps;
- `knowledge_chunks`: document relationship, deterministic index/heading,
  content, timestamps, and `vector(768)` embedding.

Unique constraints protect `SourceKey` and `(DocumentId, ChunkIndex)`.
Normal indexes cover document category, product code, and chunk ownership.
No approximate vector index was added.

The selected model is `gemini-embedding-2` with 768 dimensions. The app uses
the installed `Google.GenAI` 1.18.0 raw `EmbedContentAsync` API behind one
thin application service because current Gemini Embedding 2 guidance uses
textual retrieval prefixes: `title: ... | text: ...` for documents and
`task: search result | query: ...` for queries. `OutputDimensionality=768` and
cancellation are passed on each request. The real smoke call returned exactly
768 values.

### Chunking and ingestion

Markdown is parsed in heading/section order, grouped at paragraph boundaries,
and hard-split only when a section exceeds the maximum. The deterministic
settings are target 1,500 characters, maximum 2,000, and 200-character
overlap for forced splits. Empty headings and paragraphs are ignored, and
heading context remains in each chunk.

Ingestion computes a SHA-256 source hash, embeds chunks before persistence,
and replaces changed document chunks atomically. A document is skipped when
source key, hash, embedding model, and dimensions are unchanged. Real
ingestion produced 4 documents and 18 chunks; a second run skipped all four.

### Retrieval and grounding

`IKnowledgeSearch` is the explicit application boundary, implemented by
`PgvectorKnowledgeSearch`. It uses parameterized exact cosine distance
(`embedding <=> queryVector`), default `TopK=5`, optional category/product
filters, and source metadata mapping. The initial empirical policy is
`MaxCosineDistance=0.30`: representative supported probes returned distances
from 0.2056 to 0.2672, while the unsupported yacht-financing probe's closest
candidate was 0.3746 and was rejected. The threshold was lowered from the
original four-document calibration because the expanded corpus otherwise
admitted semantically adjacent but unsupported guidance.

`search_knowledge` is an on-demand Agent Framework function tool. Its response
contains accepted evidence content and source title/reference, but not vectors
or database internals. CRM remains the source for current customer,
opportunity, holding, interaction, and campaign facts. Suitability requires
both CRM facts and accepted knowledge evidence; missing CRM attributes are
reported as unevaluable, and no-evidence searches are not answered from model
memory. Retrieved chunks are never copied into `CrmConversationContext`.

The existing opportunity tool accepts an optional product type. It activates
`ActiveOpportunityId` only for an unambiguous result, so CUS-001's unique
Insurance result resolves to `OPP-002` while the unfiltered two-opportunity
result does not choose arbitrarily.

### Day 7 hardening pass

The chat response now carries a deduplicated `Sources` collection containing
only title, source reference, category, and product code from successful
`search_knowledge` calls in that turn. It never includes chunk content,
embeddings, distances, or database objects, and it is cleared before every
agent run so a later non-RAG answer cannot inherit an earlier source list.

The Web UI renders these as compact cards. Each card has RM-facing product or
guidance metadata, a visible `Synthetic demo source` label, and the raw
relative path only in a secondary reference disclosure. The agent still emits
source names in answer text under its grounding instructions.

The assistant composer now uses one derived processing state for the input,
Send button, busy indicator, disabled attributes, cursor, and `aria-busy`.
Live fast, multi-tool, and API-unavailable checks confirmed that the controls
transition together without timing delays.

A raw live API response and the serialized chat response contained no doubled
spaces, while the Markdown renderer performs no whitespace normalization and
its prose CSS does not justify text. Therefore no global whitespace rewrite was
added; it would risk changing Markdown semantics without evidence of a CRAB
rendering defect.

### Verification

The real native scenario succeeded:

```text
Cho tôi xem Nguyễn Văn An.
  -> CRM customer facts
Anh ấy có cơ hội nào?
  -> CRM opportunities OPP-001 and OPP-002
Cơ hội bảo hiểm đó phù hợp không?
  -> OPP-002 + insurance evidence + source references + missing-facts caveat
Ngân hàng có gói tài trợ mua du thuyền không?
  -> explicit no-evidence response
```

The Docker audit table recorded successful `search_knowledge` tool events
with duration and conversation ID, without prompts, retrieved chunks,
embeddings, or secrets. The complete test suite passes with 84 tests.

### Day 11.5 corpus extension

The synthetic RM corpus now contains eight manifest sources: the original
insurance and RM guidance plus term-deposit renewal, SME business protection,
savings and goal planning, lending consultation, and campaign communication
guidance. The term-deposit source is now a substantive renewal guide rather
than a negative-control document. Deterministic re-ingestion persists 8
documents and 52 chunks using the existing `gemini-embedding-2` / 768-dimension
contract; an unchanged follow-up run skips all 8 documents. The Knowledge
Center reads the same catalog through a safe metadata/content-preview API.

### Final bounded insurance regression pass

The final insurance pass did not alter the corpus, chunking, embedding model,
TopK, or cosine-distance threshold. It made optional knowledge category/product
filters case-insensitive because agent tool arguments use canonical values such
as Insurance while corpus metadata uses normalized keys. Grounding instructions
now require retrieval-oriented concept queries, resolve a category-qualified
opportunity through the existing product-type filter before storing a
reference, and make clear that CRM segment, wealth, holdings, campaign
membership, opportunity value, and opportunity existence are context—not
independent suitability evidence.

CUS-001 has two open opportunities, but exactly one has product type
Insurance; the filtered result therefore legitimately stores only
ActiveOpportunityId=OPP-002. An unfiltered multi-opportunity result and a
zero-match result remain unresolved. The final full observation is 25/26;
see docs/evaluation.md for the immutable snapshot history and the one
remaining non-DemoCritical source-category mismatch.

## Deliberately deferred after implementation

- broader retrieval evaluation than the Day 7 manual probe set;
- approval/review workflow for replacing synthetic demo sources with approved
  material;
- approximate indexes, reranking, hybrid search, and tokenizer dependencies;
- production-grade ingestion scheduling, retries, and administrative UI.
