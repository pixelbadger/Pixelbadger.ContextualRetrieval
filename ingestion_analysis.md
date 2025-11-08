# Document Ingestion Pipeline - Comprehensive Analysis

## System Overview

The Pixelbadger Contextual Retrieval system implements Anthropic's Contextual Retrieval RAG methodology. The ingestion pipeline is a multi-layered architecture designed to transform raw document content into contextualized, searchable chunks with embeddings stored in a vector database.

---

## Architecture Layers

### 1. API Layer (Entry Point)
**File**: `/Pixelbadger.ContextualRetrieval.Api/Controllers/IngestController.cs`

The ingestion process begins at the HTTP API endpoint:

```
POST /api/ingest
```

**Flow**:
1. Receives `IngestRequest` with `Content` and `FileName` properties
2. Uses MediatR mediator pattern to dispatch the request
3. Returns `IngestResponseDto` with status (Success/ValidationError/SystemError)

**Key Points**:
- Synchronous HTTP response (request is queued, not processed inline)
- Validation errors return 400 BadRequest
- System errors return 500 Internal Server Error
- Success returns 200 OK

---

## Application Layer - Command Pattern

### Ingest Command Handler
**File**: `/PixelBadger.ContextualRetrieval.Application/Commands/Ingest/IngestRequestHandler.cs`

Implements MediatR `IRequestHandler` pattern:

**Responsibilities**:
1. **Validation**: Checks that content is not empty
2. **Persistence**: Stores the ingest request to Azure Blob Storage via `IIngestRequestRepository`
3. **Response**: Returns status and message to API

**Important Note**: This handler does NOT process the document immediately. Instead, it:
- Assigns a unique GUID to the request
- Stores the raw request to Azure Storage
- Immediately returns success to the API client

The actual ingestion is processed asynchronously by the background service.

---

## Background Processing - Asynchronous Pipeline

### IngestBackgroundService
**File**: `/PixelBadger.ContextualRetrieval.Application/Services/IngestBackgroundService.cs`

A hosted .NET BackgroundService that continuously processes queued ingestion requests.

**Processing Flow**:
1. **Polling Interval**: Every 5 seconds, checks for pending ingest requests
2. **Batch Processing**: Retrieves up to 20 requests per batch
3. **Sequential Processing**: Processes each request individually through `IDocumentIngest`
4. **Cleanup**: Deletes processed requests from Azure Storage queue

**Pseudo-code**:
```csharp
while (!cancellationToken.IsCancellationRequested)
{
    await WaitFor5Seconds();
    var batch = await GetBatch(20);
    foreach (var request in batch)
    {
        await ProcessDocument(request);
        await DeleteFromQueue(request);
    }
}
```

---

## Core Ingestion Component

### DocumentIngest Service
**File**: `/PixelBadger.ContextualRetrieval.Application/Components/DocumentIngest.cs`

This is the orchestrator of the entire ingestion pipeline. It coordinates:
- Document chunking
- Context generation
- Embedding generation
- Storage to vector database

**Processing Steps** (for each document):

#### Step 1: Document Chunking
```csharp
List<string> chunks = _documentChunker.Chunk(content);
```

**Implementation**: `ParagraphDocumentChunker`
- Splits document by paragraph breaks (`\n\n` or `\r\n\r\n`)
- Filters out chunks smaller than 12 characters
- Removes whitespace from chunk boundaries

**Output**: List of text chunks

---

#### Step 2: Context Generation (Contextual Retrieval Key Feature)
```csharp
string context = await _contextGenerator.GenerateAsync(content, chunk);
```

**File**: `/PixelBadger.ContextualRetrieval.Application/Components/ContextGenerator.cs`

This is the core innovation - chunk contextualization using Semantic Kernel:

**Process**:
1. Sends the full document to GPT as system context
2. Provides specific chunk to contextualize
3. LLM generates succinct context describing how chunk fits in overall document

**Prompt Structure** (optimized for OpenAI prompt caching):
```
System Message:
  - Full document text
  - Instructions to generate succinct context

User Message:
  - The specific chunk to contextualize
  - Request for context

Model**: GPT-5-nano (configured)
```

**Purpose**: Improves search relevance by providing LLM-generated semantic context about each chunk's role in the document.

---

#### Step 3: Embedding Generation
```csharp
float[] embedding = await _embeddingGenerator.GenerateAsync(contextualChunk);
```

**File**: `/PixelBadger.ContextualRetrieval.Application/Components/EmbeddingGenerator.cs`

**Process**:
1. Combines chunk text with generated context: `"{chunk}\n\nContext: {context}"`
2. Sends to OpenAI text-embedding-3-large model via Semantic Kernel
3. Receives 3072-dimensional embedding vector

**Key Detail**: The embedding includes both the chunk AND its context, creating semantically rich vectors that capture chunk meaning within document context.

---

#### Step 4: Storage to Vector Database
```csharp
DocumentChunk documentChunk = new DocumentChunk
{
    Id = Guid.NewGuid().ToString(),
    DocumentId = id.ToString(),
    ChunkText = chunk,
    Context = context,
    Embedding = new ReadOnlyMemory<float>(embedding),
    SourceFile = fileName,
};

await _documentChunkRepository.UpsertAsync(documentChunk);
```

**Stored in**: SQLite with sqlite-vec extension

---

## Domain Models

### IngestRequest (Queue Model)
**File**: `/PixelBadger.ContextualRetrieval.Domain/Models/IngestRequest.cs`

```csharp
public class IngestRequest
{
    public Guid Id { get; set; }
    public string Content { get; set; }
    public string FileName { get; set; }
}
```

**Purpose**: Represents a document queued for ingestion

---

### DocumentChunk (Vector Store Model)
**File**: `/PixelBadger.ContextualRetrieval.Domain/Models/DocumentChunk.cs`

```csharp
[VectorStoreKey]
public string Id { get; set; }

[VectorStoreData(StorageName = "document_id")]
public string DocumentId { get; set; }

[VectorStoreData(StorageName = "chunk_text")]
public string ChunkText { get; set; }

[VectorStoreData(StorageName = "context")]
public string Context { get; set; }

[VectorStoreVector(Dimensions: 3072, DistanceFunction = CosineDistance)]
public ReadOnlyMemory<float> Embedding { get; set; }

[VectorStoreData(StorageName = "source_file")]
public string SourceFile { get; set; }

public double Similarity { get; set; }
```

**Key Attributes**:
- 3072-dimensional embeddings (text-embedding-3-large output)
- Cosine distance metric for similarity calculation
- Stores original chunk text AND generated context
- Tracks source file for attribution

---

## Infrastructure Layer - Data Persistence

### 1. Ingest Request Storage
**File**: `/PixelBadger.ContextualRetrieval.Infrastructure/Data/AzureStorageIngestRequestRepository.cs`

Uses Azure Blob Storage as a queue:

**Operations**:
- `AddAsync`: Serializes ingest request to JSON and uploads as blob
- `GetBatchAsync`: Lists and downloads blobs from container
- `DeleteAsync`: Removes processed blob

**Container**: `ingestrequests` in configured Azure Storage account

**Characteristics**:
- Simple but scalable
- Blobs named by request GUID
- JSON serialization for storage

---

### 2. Vector Database Storage
**File**: `/PixelBadger.ContextualRetrieval.Infrastructure/Data/SqliteDocumentChunkRepository.cs`

Uses SQLite with sqlite-vec extension for vector storage:

**Key Features**:
```csharp
SqliteVectorStore vectorStore = new SqliteVectorStore(connectionString);
SqliteCollection<int, DocumentChunk> collection = 
    vectorStore.GetCollection<int, DocumentChunk>("document_chunks");
```

**Operations**:
- `InitializeAsync`: Creates/ensures collection exists
- `UpsertAsync`: Inserts or updates document chunk with embedding
- `QueryAsync`: Vector similarity search using cosine distance

**Vector Search**:
```csharp
await foreach (VectorSearchResult<DocumentChunk> result 
    in _collection.SearchAsync(queryEmbedding, topK))
{
    result.Record.Similarity = result.Score;
    results.Add(result.Record);
}
```

---

## Semantic Kernel Integration

### Configuration
**File**: `/PixelBadger.ContextualRetrieval.Infrastructure/DependencyInjection.cs`

Semantic Kernel is configured with:

```csharp
// Chat Completion for context generation
kernelBuilder.AddOpenAIChatCompletion(
    modelName: "gpt-5-nano",
    openAIClient: client);

// Embedding Generation
kernelBuilder.AddOpenAIEmbeddingGenerator(
    modelName: "text-embedding-3-large",
    openAIClient: client);
```

**Services Exposed**:
- `IChatCompletionService`: For context generation prompts
- `IEmbeddingGenerator<string, Embedding<float>>`: For vectorization

---

## Dependency Injection & Wiring

### Application Layer Registration
**File**: `/PixelBadger.ContextualRetrieval.Application/DependencyInjection.cs`

```csharp
public static IServiceCollection AddApplication(this IServiceCollection services)
{
    // MediatR for command handling
    services.AddMediatR(config => 
        config.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

    // Background service
    services.AddHostedService<IngestBackgroundService>();

    // Components (all singletons for efficiency)
    services.AddSingleton<IDocumentChunker, ParagraphDocumentChunker>();
    services.AddSingleton<IDocumentIngest, DocumentIngest>();
    services.AddSingleton<IContextGenerator, ContextGenerator>();
    services.AddSingleton<IEmbeddingGenerator, EmbeddingGenerator>();

    return services;
}
```

### Infrastructure Registration
**File**: `/PixelBadger.ContextualRetrieval.Infrastructure/DependencyInjection.cs`

- Configures OpenAI client with API key and retry policy
- Builds Semantic Kernel with both chat and embedding services
- Registers Azure Blob Storage container for ingest queue
- Registers SQLite vector store repository

---

## Configuration Requirements

**File**: `/Pixelbadger.ContextualRetrieval.Api/appsettings.json`

```json
{
  "Azure": {
    "Storage": {
      "ConnectionString": "DefaultEndpointsProtocol=https;..."
    }
  },
  "OpenAI": {
    "ApiKey": "sk-...",
    "ChatModel": "gpt-5-nano",
    "EmbeddingModel": "text-embedding-3-large"
  },
  "Database": {
    "ConnectionString": "Data Source=vectorstore.db"
  }
}
```

---

## Complete Ingestion Flow Diagram

```
[1. HTTP POST /api/ingest]
    ↓
[2. IngestController]
    ↓
[3. IngestRequestHandler (MediatR)]
    ├─ Validates content
    ├─ Creates IngestRequest entity with GUID
    └─ Stores to Azure Blob Storage queue
    ↓
[Return 200 OK to client]

[Meanwhile - Background Service runs every 5 seconds]
    ↓
[4. IngestBackgroundService]
    └─ GetBatchAsync(20) from Azure Storage
    ↓
[5. DocumentIngest (for each request)]
    ├─ ParagraphDocumentChunker
    │   └─ Split by paragraphs → List<Chunk>
    │
    ├─ [For each chunk]:
    │   ├─ ContextGenerator (uses Semantic Kernel)
    │   │   ├─ Full document to GPT (cached)
    │   │   ├─ Specific chunk to contextualize
    │   │   └─ Returns: Succinct context string
    │   │
    │   ├─ Combine chunk + context
    │   │
    │   ├─ EmbeddingGenerator (uses Semantic Kernel)
    │   │   ├─ Send "chunk\n\nContext: {context}"
    │   │   └─ Returns: 3072-dim float[] embedding
    │   │
    │   └─ Create DocumentChunk entity
    │       ├─ Original chunk text
    │       ├─ Generated context
    │       ├─ 3072-dim embedding
    │       └─ Source file name
    │
    ├─ SqliteDocumentChunkRepository.UpsertAsync()
    │   └─ Store to SQLite with sqlite-vec
    │
    └─ IngestRequestRepository.DeleteAsync()
        └─ Remove from Azure queue
```

---

## Contextual Retrieval Methodology

### How It Improves Search

**Without Contextual Retrieval**:
- Chunk embedding only captures local semantic meaning
- Generic chunks may match multiple contexts poorly

**With Contextual Retrieval** (This system):
1. **Context Generation**: LLM reads full document and chunk
2. **Semantic Enrichment**: Adds explicit context: "This chunk discusses X within the context of Y"
3. **Embedded Context**: Vector includes semantic information about chunk's role in document
4. **Better Relevance**: Searches return results that are both semantically similar AND contextually appropriate

**Example**:
- Chunk: "The temperature increased."
- Context (generated): "This refers to a cooling system malfunction in Section 3"
- Embedding now captures both the literal meaning AND context about temperature in machinery

---

## Key Dependencies

### NuGet Packages

**Application Layer**:
- MediatR v12.5.0 - Command/handler pattern
- Microsoft.Extensions.Hosting.Abstractions - Background service abstraction

**Infrastructure Layer**:
- Azure.Storage.Blobs v12.25.0 - Blob queue storage
- Microsoft.SemanticKernel v1.62.0 - AI orchestration
- Microsoft.SemanticKernel.Connectors.OpenAI v1.62.0 - OpenAI integration
- Microsoft.SemanticKernel.Connectors.SqliteVec v1.62.0-preview - Vector search

**Framework**: .NET 9.0

---

## Error Handling

### Levels of Error Handling

1. **API Level**:
   - Empty content validation
   - HTTP status codes for different error types

2. **Command Handler Level**:
   - Try-catch wrapping
   - Logging via ILogger

3. **DocumentIngest Level**:
   - Individual chunk processing (one failure doesn't stop batch)
   - Logging for debugging

4. **Repository Level**:
   - Azure Storage operations with proper cancellation tokens
   - Vector store try-catch for database errors

---

## Performance Characteristics

### Ingestion Speed Factors

1. **Chunking**: O(n) document length - very fast
2. **Context Generation**: Bottleneck - 1 LLM call per chunk (with prompt caching optimization)
3. **Embedding Generation**: 1 API call per chunk
4. **Storage**: SQLite write performance
5. **Batch Processing**: 20 documents at a time from queue

### Optimization Strategies

1. **OpenAI Prompt Caching**: 
   - Full document sent once as system message (cached)
   - Only chunk varies per request
   - Reduces token usage and latency

2. **Batch Processing**: 
   - 20 documents per poll cycle
   - Efficient queue management

3. **Singleton Services**:
   - Chunker, ingester, generators registered as singletons
   - Avoid repeated initialization

---

## Integration Points

### MCP Server
- API exposes MCP server at `/mcp` endpoint
- Enables integration with MCP clients for search capability

### Search/Retrieval (Uses same embeddings)
- `SearchRequestHandler` uses identical embedding model
- Vector similarity search across stored chunks
- Returns chunks with both text AND context

---

## Summary

The ingestion pipeline is a sophisticated multi-stage architecture that:

1. **Queues documents** via HTTP API to Azure Storage
2. **Processes asynchronously** via background service
3. **Chunks intelligently** using paragraph breaks
4. **Contextualizes chunks** using GPT with full document context
5. **Generates embeddings** of chunk+context pairs
6. **Stores with vector search** in SQLite with sqlite-vec extension

This implementation of Contextual Retrieval ensures that document chunks are not just semantically similar to queries, but also contextually appropriate within their source documents.
