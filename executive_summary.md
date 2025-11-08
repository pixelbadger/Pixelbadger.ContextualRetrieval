# Pixelbadger Contextual Retrieval - Document Ingestion Pipeline Summary

## Quick Overview

The Pixelbadger Contextual Retrieval system implements Anthropic's Contextual Retrieval RAG methodology using a sophisticated multi-layer architecture. When a document is submitted for ingestion, it undergoes a complete transformation pipeline that chunks it, contextualizes each chunk using an LLM, generates embeddings, and stores everything in a vector database for semantic search.

---

## The Ingestion Journey

### 1. API Entry Point
**Endpoint**: `POST /api/ingest`

Client sends document content and filename. The API immediately acknowledges receipt with a 200 OK response, but the actual processing happens asynchronously in the background.

```
Client → HTTP Request → IngestController → Returns 200 OK (async)
```

### 2. Request Queuing
The ingest request is validated and queued to Azure Blob Storage for background processing. This decouples the HTTP response from the CPU-intensive processing.

```
IngestRequestHandler → Validates → Stores to Azure Blobs → Returns to client
```

### 3. Background Processing
Every 5 seconds, a background service polls the queue, retrieves up to 20 documents, and processes them sequentially through the ingestion pipeline.

```
IngestBackgroundService → Polls every 5s → Gets batch → Processes each → Deletes from queue
```

### 4. Document Chunking
Documents are split into chunks using paragraph breaks as delimiters. Tiny chunks (< 12 characters) are filtered out.

```
Raw document → Split by \n\n → Filter small chunks → List<Chunks>
```

### 5. Context Generation (The Innovation)
**This is the core of Contextual Retrieval**

For each chunk, an LLM (GPT-5-nano) reads the full document and generates succinct context describing how that chunk fits within the overall document. This context is crucial for improving search relevance.

```
For each chunk:
  Full document + Chunk → GPT-5-nano → LLM-generated context
  "This discusses X in the context of Y"
```

**Optimization**: The full document is cached in the prompt system message, so each chunk request only needs to send the variable part, reducing token usage.

### 6. Embedding Generation
The chunk text is combined with its generated context and sent to the embedding model (text-embedding-3-large), producing a 3072-dimensional vector that captures both semantic meaning and contextual information.

```
Chunk + Context → text-embedding-3-large → float[3072] embedding
```

### 7. Vector Database Storage
The chunk, context, embedding, and metadata are stored in SQLite with the sqlite-vec extension, enabling fast cosine similarity search.

```
{id, chunk_text, context, embedding[3072], source_file} → SQLite → Indexed for search
```

---

## Key Architecture Components

### 1. API Layer
- **File**: `IngestController.cs`
- **Role**: HTTP endpoint for document submission
- **Pattern**: Returns immediately, processing happens asynchronously

### 2. Application Layer - Commands
- **Files**: `IngestRequest.cs`, `IngestRequestHandler.cs`
- **Pattern**: MediatR command/handler pattern
- **Role**: Validates and queues requests

### 3. Application Layer - Components
- **DocumentIngest.cs**: Orchestrates the entire pipeline
- **ParagraphDocumentChunker.cs**: Splits documents into chunks
- **ContextGenerator.cs**: Uses Semantic Kernel + GPT to generate context
- **EmbeddingGenerator.cs**: Uses Semantic Kernel + OpenAI embeddings

### 4. Background Service
- **File**: `IngestBackgroundService.cs`
- **Role**: Continuously processes queued requests
- **Schedule**: Polls every 5 seconds, batch size 20

### 5. Infrastructure Layer
- **AzureStorageIngestRequestRepository**: Queue storage in Azure Blobs
- **SqliteDocumentChunkRepository**: Vector storage with sqlite-vec
- **Semantic Kernel Configuration**: Sets up OpenAI integration

### 6. Domain Models
- **IngestRequest**: Represents a queued document
- **DocumentChunk**: Represents a stored, indexed chunk with embedding

---

## Technology Stack

### Frameworks & Libraries
- **.NET 9.0**: Runtime framework
- **ASP.NET Core**: Web API
- **MediatR**: Command/handler pattern implementation
- **Semantic Kernel 1.62.0**: AI orchestration and OpenAI integration

### External Services
- **OpenAI API**:
  - `text-embedding-3-large`: 3072-dimensional embeddings
  - `gpt-5-nano`: Context generation via chat completion
- **Azure Storage**: Blob storage for ingest queue
- **SQLite + sqlite-vec**: Vector database with cosine distance search

---

## The Contextual Retrieval Advantage

**Standard RAG Problem**:
- Chunk embeddings only capture local semantic meaning
- A chunk like "The temperature increased" loses document context when stored as a vector

**Contextual Retrieval Solution**:
1. Read full document (cached for efficiency)
2. Analyze each chunk's role in the document
3. Generate explicit context: "This describes a cooling system failure in Section 3"
4. Embed the chunk + context together
5. Vector now captures BOTH semantic meaning AND contextual significance

**Result**: Search queries return chunks that are not just semantically similar, but contextually appropriate within their source documents.

---

## Data Flow Diagram

```
HTTP POST /api/ingest
  ↓
IngestController
  ↓
IngestRequestHandler (MediatR)
  ├─ Validate
  └─ Queue to Azure Blob
  ↓
Return 200 OK to client

[Background - Every 5 seconds]
  ↓
IngestBackgroundService
  ├─ Poll Azure queue
  ├─ Get up to 20 documents
  └─ For each document:
      ↓
    DocumentIngest orchestrator
      ├─ Chunk (ParagraphDocumentChunker)
      │ └─ List<Chunk>
      │
      ├─ For each chunk:
      │ ├─ Generate context (ContextGenerator + GPT)
      │ ├─ Generate embedding (EmbeddingGenerator + text-embedding-3-large)
      │ ├─ Create DocumentChunk model
      │ └─ Store to SQLite (SqliteDocumentChunkRepository)
      │
      └─ Delete from queue
```

---

## Configuration Requirements

### appsettings.json
```json
{
  "Azure": {
    "Storage": {
      "ConnectionString": "Azure Storage account connection string"
    }
  },
  "OpenAI": {
    "ApiKey": "OpenAI API key",
    "ChatModel": "gpt-5-nano",
    "EmbeddingModel": "text-embedding-3-large"
  },
  "Database": {
    "ConnectionString": "Data Source=path/to/vectorstore.db"
  }
}
```

### Requirements
- Azure Storage Account (for ingest queue)
- OpenAI API Key (with access to gpt-5-nano and text-embedding-3-large)
- SQLite database file (created automatically if doesn't exist)

---

## Performance Characteristics

### Processing Speed
- **Fast**: Document chunking (O(n) where n = document length)
- **Slow**: Context generation and embedding generation (API calls)

### Bottlenecks
1. **Context Generation**: ~200-500ms per chunk (with prompt caching optimization)
2. **Embedding Generation**: ~50-150ms per chunk

### Total Time
- 20-chunk document: ~5-13 seconds
- 100-chunk document: ~25-65 seconds

### Optimizations Implemented
1. **OpenAI Prompt Caching**: Full document cached in system message, only chunk varies per request
2. **Batch Processing**: 20 documents processed per poll cycle
3. **Singleton Services**: All components registered as singletons for efficiency
4. **Asynchronous Processing**: Non-blocking HTTP response to client

---

## Integration Points

### MCP Server
The API exposes an MCP (Model Context Protocol) server at `/mcp` endpoint, enabling integration with MCP clients for search capability.

### Search Retrieval
The SearchRequestHandler uses the identical embedding model to search across stored chunks:
1. Converts search query to embedding (text-embedding-3-large)
2. Performs cosine similarity search in SQLite
3. Returns top-K chunks with original text + generated context

---

## Dependency Injection Architecture

### Application Layer
```csharp
services.AddSingleton<IDocumentChunker, ParagraphDocumentChunker>();
services.AddSingleton<IDocumentIngest, DocumentIngest>();
services.AddSingleton<IContextGenerator, ContextGenerator>();
services.AddSingleton<IEmbeddingGenerator, EmbeddingGenerator>();
services.AddHostedService<IngestBackgroundService>();
```

### Infrastructure Layer
```csharp
// Semantic Kernel setup
Kernel = Kernel.CreateBuilder()
    .AddOpenAIChatCompletion("gpt-5-nano")
    .AddOpenAIEmbeddingGenerator("text-embedding-3-large")
    .Build();

// Repository registration
services.AddSingleton<IIngestRequestRepository, 
    AzureStorageIngestRequestRepository>();
services.AddSingleton<IDocumentChunkRepository, 
    SqliteDocumentChunkRepository>();
```

---

## Error Handling Strategy

### Multiple Layers
1. **API Level**: HTTP status codes (200/400/500)
2. **Handler Level**: Try-catch with logging
3. **Component Level**: Individual chunk failure doesn't stop batch
4. **Repository Level**: Azure and SQLite operation error handling

### Status Codes
- 200 OK: Document queued successfully
- 400 Bad Request: Content validation failed
- 500 Internal Server Error: System error during queueing

---

## Key Design Decisions

### 1. Asynchronous Processing
Documents are queued and processed asynchronously, not inline during HTTP request. This allows for:
- Fast API response
- Scalable processing (can adjust batch size)
- Non-blocking user experience

### 2. Contextual Enrichment
Each chunk is contextualized using the full document, implementing Anthropic's methodology:
- Improves search relevance
- Captures semantic role in document
- Uses prompt caching for efficiency

### 3. Azure Blob Queue
Simple blob storage used as queue instead of complex message bus:
- Low operational complexity
- Automatic durability
- Easy to scale

### 4. SQLite + sqlite-vec
Local vector database with sqlite-vec extension:
- No external service dependency
- Efficient cosine distance search
- Good for moderate-scale applications

### 5. Semantic Kernel Integration
Single orchestration layer for both context generation and embeddings:
- Consistent OpenAI integration
- Centralized configuration
- Easier testing and mocking

---

## File Organization Summary

```
API Layer
├── IngestController.cs (entry point)
├── IngestRequestDto/ResponseDto (request/response)
└── Program.cs (startup & DI)

Application Layer
├── Commands/Ingest/* (queuing logic)
├── Components/* (pipeline orchestration)
└── Services/IngestBackgroundService (polling & processing)

Domain Layer
├── Models/* (IngestRequest, DocumentChunk)
└── Data/* (Repository interfaces)

Infrastructure Layer
├── Data/* (Repository implementations)
└── DependencyInjection.cs (Semantic Kernel setup)
```

---

## Process Flow Summary

```
1. Client submits document via HTTP POST /api/ingest
   ↓ (Fast response)
2. IngestRequestHandler validates and queues to Azure Storage
   ↓ (Returns 200 OK immediately)
3. Background service polls queue every 5 seconds
   ↓
4. For each document:
   a. Chunk using paragraph breaks
   b. For each chunk:
      - Generate context using GPT-5-nano (full doc cached)
      - Generate embedding using text-embedding-3-large (chunk+context)
      - Store to SQLite with cosine distance indexing
   c. Delete from queue
   ↓
5. Chunks available for semantic search immediately
```

---

## Conclusion

The Pixelbadger Contextual Retrieval system implements a production-ready document ingestion pipeline that:

1. **Accepts documents** via simple HTTP API
2. **Queues asynchronously** for non-blocking user experience
3. **Chunks intelligently** by paragraph boundaries
4. **Contextualizes** using LLM to enhance semantic search
5. **Vectorizes** with OpenAI embeddings
6. **Stores efficiently** in SQLite with vector search
7. **Integrates seamlessly** with Semantic Kernel for AI orchestration

The implementation of Contextual Retrieval ensures that documents can be searched not just for semantic similarity, but for contextual relevance within their source documents.

---

## Quick Reference: Key Files

| Component | File | Purpose |
|-----------|------|---------|
| API Entry | `IngestController.cs` | HTTP endpoint for document submission |
| Queuing | `IngestRequestHandler.cs` | Validates and queues to Azure |
| Background | `IngestBackgroundService.cs` | Polls and processes queue |
| Orchestration | `DocumentIngest.cs` | Coordinates chunking → context → embedding → storage |
| Chunking | `ParagraphDocumentChunker.cs` | Splits document into paragraphs |
| Context | `ContextGenerator.cs` | Uses GPT to generate context |
| Embedding | `EmbeddingGenerator.cs` | Uses OpenAI embeddings |
| Queue Storage | `AzureStorageIngestRequestRepository.cs` | Azure Blob queue |
| Vector Storage | `SqliteDocumentChunkRepository.cs` | SQLite vector database |
| Configuration | `appsettings.json` | API keys and connection strings |
| Models | `DocumentChunk.cs`, `IngestRequest.cs` | Domain models |

