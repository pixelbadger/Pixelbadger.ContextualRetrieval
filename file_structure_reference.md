# Document Ingestion - File Structure and Code Reference

## Complete File Paths and Organization

```
/home/user/Pixelbadger.ContextualRetrieval/
├── code/
│   ├── Pixelbadger.ContextualRetrieval.Api/
│   │   ├── Controllers/
│   │   │   ├── IngestController.cs          ← API ENTRY POINT
│   │   │   └── SearchController.cs
│   │   ├── Dtos/
│   │   │   ├── IngestRequestDto.cs
│   │   │   ├── IngestResponseDto.cs
│   │   │   └── ...
│   │   ├── Tools/
│   │   ├── appsettings.json                 ← CONFIGURATION
│   │   ├── Program.cs                       ← STARTUP & DI
│   │   └── PixelBadger.ContextualRetrieval.Api.csproj
│   │
│   ├── PixelBadger.ContextualRetrieval.Application/
│   │   ├── Commands/
│   │   │   ├── Ingest/
│   │   │   │   ├── IngestRequest.cs         ← COMMAND
│   │   │   │   ├── IngestRequestHandler.cs  ← HANDLER (QUEUES)
│   │   │   │   └── IngestResponse.cs
│   │   │   ├── Search/
│   │   │   │   ├── SearchRequest.cs
│   │   │   │   ├── SearchRequestHandler.cs  ← SEARCH (USES EMBEDDINGS)
│   │   │   │   └── SearchResponse.cs
│   │   │   └── IResponse.cs
│   │   ├── Components/
│   │   │   ├── IDocumentChunker.cs
│   │   │   ├── IDocumentIngest.cs           ← ORCHESTRATOR INTERFACE
│   │   │   ├── DocumentIngest.cs            ← ORCHESTRATOR (CORE LOGIC)
│   │   │   ├── IContextGenerator.cs
│   │   │   ├── ContextGenerator.cs          ← CONTEXT GENERATION
│   │   │   ├── IEmbeddingGenerator.cs
│   │   │   ├── EmbeddingGenerator.cs        ← EMBEDDING GENERATION
│   │   │   └── ParagraphDocumentChunker.cs  ← CHUNKING
│   │   ├── Services/
│   │   │   └── IngestBackgroundService.cs   ← BACKGROUND QUEUE PROCESSOR
│   │   ├── Dtos/
│   │   │   ├── SearchResultDto.cs
│   │   │   └── ...
│   │   ├── DependencyInjection.cs           ← APP LAYER DI
│   │   └── PixelBadger.ContextualRetrieval.Application.csproj
│   │
│   ├── PixelBadger.ContextualRetrieval.Domain/
│   │   ├── Models/
│   │   │   ├── IngestRequest.cs             ← QUEUE MODEL
│   │   │   └── DocumentChunk.cs             ← VECTOR STORE MODEL
│   │   ├── Data/
│   │   │   ├── IIngestRequestRepository.cs  ← QUEUE REPO INTERFACE
│   │   │   └── IDocumentChunkRepository.cs  ← VECTOR REPO INTERFACE
│   │   └── PixelBadger.ContextualRetrieval.Domain.csproj
│   │
│   └── PixelBadger.ContextualRetrieval.Infrastructure/
│       ├── Data/
│       │   ├── AzureStorageIngestRequestRepository.cs  ← QUEUE IMPLEMENTATION
│       │   └── SqliteDocumentChunkRepository.cs         ← VECTOR DB IMPLEMENTATION
│       ├── DependencyInjection.cs           ← INFRA DI (SEMANTIC KERNEL SETUP)
│       └── PixelBadger.ContextualRetrieval.Infrastructure.csproj
│
└── README.md
```

---

## Flow: API Request to Database Storage

### 1. CLIENT REQUEST

**Request Format**:
```json
POST /api/ingest
Content-Type: application/json

{
  "content": "Long document text with multiple paragraphs...",
  "fileName": "document.txt"
}
```

---

### 2. INGEST CONTROLLER

**File**: `/Pixelbadger.ContextualRetrieval.Api/Controllers/IngestController.cs`

**Entry Point**:
```csharp
[HttpPost]
public async Task<ActionResult<IngestResponseDto>> IngestDocument(
    [FromBody] IngestRequest request)
{
    // Map DTO to command
    IngestResponse ingestResponse = await _mediator.Send(
        new IngestRequest
        {
            Content = request.Content,
            FileName = request.FileName
        });

    // Return appropriate status
    return ingestResponse.Status switch
    {
        Status.Success => Ok(dto),
        Status.ValidationError => BadRequest(dto),
        Status.SystemError => StatusCode(500, dto),
    };
}
```

**Response** (immediate, asynchronous):
```json
HTTP 200 OK

{
  "message": "Prepared document for ingest: document.txt"
}
```

---

### 3. INGEST REQUEST HANDLER

**File**: `/PixelBadger.ContextualRetrieval.Application/Commands/Ingest/IngestRequestHandler.cs`

**MediatR Handler** - processes the ingest command:

```csharp
public class IngestRequestHandler : IRequestHandler<IngestRequest, IngestResponse>
{
    public async Task<IngestResponse> Handle(IngestRequest request, ...)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(request.Content))
        {
            return new IngestResponse
            {
                Message = "Content cannot be empty",
                Status = Status.ValidationError
            };
        }

        // QUEUE TO AZURE STORAGE
        await _ingestRequestRepository.AddAsync(
            new Domain.Model.IngestRequest
            {
                Id = Guid.NewGuid(),           // Unique identifier
                Content = request.Content,
                FileName = request.FileName,
            },
            cancellationToken);

        return new IngestResponse
        {
            Message = $"Prepared document for ingest: {request.FileName}",
            Status = Status.Success
        };
    }
}
```

**Key Point**: Returns immediately after queuing. Actual processing happens in background.

---

### 4. QUEUE STORAGE (Azure Blob)

**File**: `/PixelBadger.ContextualRetrieval.Infrastructure/Data/AzureStorageIngestRequestRepository.cs`

**Storage Implementation**:
```csharp
public async Task AddAsync(IngestRequest ingestRequest, CancellationToken cancellationToken)
{
    // Create blob client with request ID as blob name
    BlobClient blobClient = _blobContainerClient.GetBlobClient($"{ingestRequest.Id}");
    
    // Serialize to JSON
    BinaryData payload = BinaryData.FromString(
        JsonSerializer.Serialize(ingestRequest));
    
    // Upload to Azure Blob Storage
    await blobClient.UploadAsync(payload, cancellationToken);
}
```

**Result**: Document queued in `ingestrequests` container as JSON blob

---

### 5. BACKGROUND SERVICE POLLING

**File**: `/PixelBadger.ContextualRetrieval.Application/Services/IngestBackgroundService.cs`

**Background Processing Loop**:
```csharp
protected override async Task ExecuteAsync(CancellationToken stoppingToken)
{
    PeriodicTimer time = new(TimeSpan.FromSeconds(5));

    while (await time.WaitForNextTickAsync(stoppingToken))
    {
        await DoProcessing(stoppingToken);
    }
}

private async Task DoProcessing(CancellationToken stoppingToken)
{
    const int BatchSize = 20;

    var requests = await _ingestRequestRepository.GetBatchAsync(
        BatchSize, stoppingToken);
    
    while (requests.Count > 0)
    {
        foreach (var request in requests)
        {
            // PROCESS EACH DOCUMENT
            await _documentIngestService.IngestAsync(
                request.Id,
                request.Content,
                request.FileName);
            
            // DELETE FROM QUEUE
            await _ingestRequestRepository.DeleteAsync(
                request.Id,
                CancellationToken.None);
        }
        
        // GET NEXT BATCH
        requests = await _ingestRequestRepository.GetBatchAsync(
            BatchSize, stoppingToken);
    }
}
```

**Flow**: Poll every 5 seconds → Get up to 20 queued documents → Process → Delete → Repeat

---

### 6. DOCUMENT INGESTION ORCHESTRATOR

**File**: `/PixelBadger.ContextualRetrieval.Application/Components/DocumentIngest.cs`

**Core Pipeline Orchestration**:
```csharp
public async Task IngestAsync(Guid id, string content, string fileName)
{
    // STEP 1: CHUNK THE DOCUMENT
    List<string> chunks = _documentChunker.Chunk(content);

    // STEP 2-4: FOR EACH CHUNK
    for (int i = 0; i < chunks.Count; i++)
    {
        string chunk = chunks[i];

        // STEP 2: GENERATE CONTEXT
        string context = await _contextGenerator.GenerateAsync(
            content,    // Full document for context
            chunk);     // Specific chunk to contextualize
        
        // Combine for embedding
        string contextualChunk = $"{chunk}\n\nContext: {context}";

        // STEP 3: GENERATE EMBEDDING
        float[] embedding = await _embeddingGenerator.GenerateAsync(
            contextualChunk);

        // STEP 4: CREATE DOMAIN MODEL
        DocumentChunk documentChunk = new DocumentChunk
        {
            Id = Guid.NewGuid().ToString(),
            DocumentId = id.ToString(),
            ChunkText = chunk,
            Context = context,
            Embedding = new ReadOnlyMemory<float>(embedding),
            SourceFile = fileName,
        };

        // STEP 5: STORE TO VECTOR DATABASE
        await _documentChunkRepository.UpsertAsync(documentChunk);
    }
}
```

---

### 6a. DOCUMENT CHUNKING

**File**: `/PixelBadger.ContextualRetrieval.Api/Services/ParagraphDocumentChunker.cs`
(Note: Located in Api.Services, implements Application Components interface)

**Chunking Strategy**:
```csharp
public class ParagraphDocumentChunker : IDocumentChunker
{
    public List<string> Chunk(string document)
    {
        // Split by paragraph breaks
        string[] paragraphs = document.Split(
            new[] { "\n\n", "\r\n\r\n" },
            StringSplitOptions.RemoveEmptyEntries);

        return paragraphs
            .Where(p => 
                !string.IsNullOrWhiteSpace(p) && 
                p.Length > 12)  // Minimum 12 characters
            .Select(p => p.Trim())
            .ToList();
    }
}
```

**Output**: `List<string>` containing document chunks

---

### 6b. CONTEXT GENERATION (Contextual Retrieval Core)

**File**: `/PixelBadger.ContextualRetrieval.Application/Components/ContextGenerator.cs`

**Context Generation Process**:
```csharp
public class ContextGenerator : IContextGenerator
{
    private readonly IChatCompletionService _chatService;

    public async Task<string> GenerateAsync(string document, string chunk)
    {
        // Optimized for OpenAI prompt caching
        // Static content (full document) first, then dynamic chunk
        
        string systemMessage = $@"You are an expert at contextualizing 
document chunks for search retrieval...

<document>
{document}
</document>

Instructions: When given a chunk from the above document, provide a 
short succinct context to situate this chunk within the overall document...";

        string userMessage = $@"Here is the chunk we want to situate:

<chunk>
{chunk}
</chunk>

Provide the succinct context for this chunk:";

        // Use ChatHistory for proper conversation structure
        ChatHistory chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage(systemMessage);
        chatHistory.AddUserMessage(userMessage);

        // Call gpt-5-nano via Semantic Kernel
        ChatMessageContent result = 
            await _chatService.GetChatMessageContentAsync(chatHistory);
        
        return result.Content ?? "";
    }
}
```

**Output**: String containing LLM-generated context

**Prompt Optimization**: 
- Full document in system message (static, cached by OpenAI)
- Only chunk varies per request (dynamic)
- Reduces token usage and improves latency

---

### 6c. EMBEDDING GENERATION

**File**: `/PixelBadger.ContextualRetrieval.Application/Components/EmbeddingGenerator.cs`

**Embedding Process**:
```csharp
public class EmbeddingGenerator : IEmbeddingGenerator
{
    private readonly IEmbeddingGenerator<string, Embedding<float>> 
        _embeddingGenerator;

    public async Task<float[]> GenerateAsync(string text)
    {
        // Call OpenAI text-embedding-3-large via Semantic Kernel
        GeneratedEmbeddings<Embedding<float>> embedding = 
            await _embeddingGenerator.GenerateAsync(new[] { text });
        
        // Convert to array
        return embedding.Single().Vector.ToArray();
    }
}
```

**Input**: `"{chunk}\n\nContext: {context}"`  
**Model**: `text-embedding-3-large`  
**Output**: `float[3072]` - 3072-dimensional vector

---

### 6d. DOCUMENT CHUNK MODEL

**File**: `/PixelBadger.ContextualRetrieval.Domain/Models/DocumentChunk.cs`

**Domain Model**:
```csharp
public class DocumentChunk
{
    [VectorStoreKey]
    public string Id { get; set; } = string.Empty;

    [VectorStoreData(StorageName = "document_id")]
    public string DocumentId { get; set; } = string.Empty;

    [VectorStoreData(StorageName = "chunk_text")]
    public string ChunkText { get; set; } = string.Empty;

    [VectorStoreData(StorageName = "context")]
    public string Context { get; set; } = string.Empty;

    [VectorStoreVector(
        Dimensions: 3072,
        DistanceFunction = DistanceFunction.CosineDistance)]
    public ReadOnlyMemory<float> Embedding { get; set; }

    [VectorStoreData(StorageName = "source_file")]
    public string SourceFile { get; set; } = string.Empty;

    public double Similarity { get; set; }  // Set during search
}
```

**Key Attributes**:
- `VectorStoreKey`: Primary key for vector store
- `VectorStoreData`: Metadata fields (searchable)
- `VectorStoreVector`: The embedding vector with cosine distance metric

---

### 6e. VECTOR DATABASE STORAGE

**File**: `/PixelBadger.ContextualRetrieval.Infrastructure/Data/SqliteDocumentChunkRepository.cs`

**Storage Implementation**:
```csharp
public class SqliteDocumentChunkRepository : IDocumentChunkRepository
{
    private readonly SqliteCollection<int, DocumentChunk> _collection;

    public SqliteDocumentChunkRepository(string connectionString)
    {
        // Create vector store
        SqliteVectorStore vectorStore = 
            new SqliteVectorStore(connectionString);
        
        // Get/create collection
        _collection = vectorStore.GetCollection<int, DocumentChunk>(
            "document_chunks");
    }

    public async Task InitializeAsync()
    {
        // Create table if not exists
        await _collection.EnsureCollectionExistsAsync();
    }

    public async Task UpsertAsync(DocumentChunk chunk)
    {
        // Insert or update chunk with embedding
        await _collection.UpsertAsync(chunk);
    }

    public async Task<List<DocumentChunk>> QueryAsync(
        float[] queryEmbedding, 
        int topK = 5)
    {
        List<DocumentChunk> results = new();

        // Vector similarity search
        await foreach (VectorSearchResult<DocumentChunk> result 
            in _collection.SearchAsync(queryEmbedding, topK))
        {
            if (result.Record != null)
            {
                result.Record.Similarity = result.Score ?? 0.0;
                results.Add(result.Record);
            }
        }

        return results;
    }
}
```

**Technology Stack**:
- SQLite database
- sqlite-vec extension for vector operations
- Cosine distance metric for similarity

---

## Semantic Kernel Configuration

**File**: `/PixelBadger.ContextualRetrieval.Infrastructure/DependencyInjection.cs`

**Complete Setup**:
```csharp
public static IServiceCollection AddInfrastructure(
    this IServiceCollection services, 
    IConfiguration configuration)
{
    // 1. Configure OpenAI client
    string? apiKey = configuration["OpenAI:ApiKey"];
    OpenAIClient openAIClient = new(
        new ApiKeyCredential(apiKey),
        new() { RetryPolicy = new ClientRetryPolicy(5) });

    // 2. Build Semantic Kernel
    IKernelBuilder kernelBuilder = Kernel.CreateBuilder();
    
    // Add Chat Completion (for context generation)
    kernelBuilder.AddOpenAIChatCompletion(
        configuration["OpenAI:ChatModel"] ?? "gpt-5-nano",
        openAIClient);

    // Add Embedding Generator (for vectorization)
    kernelBuilder.AddOpenAIEmbeddingGenerator(
        configuration["OpenAI:EmbeddingModel"] ?? 
            "text-embedding-3-large",
        openAIClient);

    Kernel kernel = kernelBuilder.Build();

    // 3. Register kernel and services
    services.AddSingleton(kernel);
    services.AddSingleton(
        kernel.GetRequiredService<IChatCompletionService>());
    services.AddSingleton(
        kernel.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>());

    // 4. Register repositories
    services.AddSingleton(s => 
        new BlobContainerClient(
            configuration["Azure:Storage:ConnectionString"],
            "ingestrequests"));
    
    services.AddSingleton<IIngestRequestRepository, 
        AzureStorageIngestRequestRepository>();

    string connectionString = configuration["Database:ConnectionString"];
    services.AddSingleton<IDocumentChunkRepository, 
        SqliteDocumentChunkRepository>(
            c => new SqliteDocumentChunkRepository(connectionString));

    return services;
}
```

---

## Startup & Dependency Injection Wiring

**File**: `/Pixelbadger.ContextualRetrieval.Api/Program.cs`

**Complete Application Setup**:
```csharp
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Add API services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add Application Layer
builder.Services.AddApplication();

// Add Infrastructure Layer
builder.Services.AddInfrastructure(builder.Configuration);

// Add MCP Server
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

WebApplication app = builder.Build();

// Initialize vector store (create table if needed)
using (IServiceScope scope = app.Services.CreateScope())
{
    IDocumentChunkRepository vectorStore = 
        scope.ServiceProvider.GetRequiredService<IDocumentChunkRepository>();
    await vectorStore.InitializeAsync();
}

// Configure HTTP pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

// Map MCP endpoints
app.MapMcp("/mcp");

app.Run();
```

---

## Application Layer Dependency Injection

**File**: `/PixelBadger.ContextualRetrieval.Application/DependencyInjection.cs`

**Application Services Registration**:
```csharp
public static IServiceCollection AddApplication(
    this IServiceCollection services)
{
    // Register MediatR handlers
    services.AddMediatR(config =>
    {
        config.RegisterServicesFromAssembly(
            typeof(DependencyInjection).Assembly);
    });

    // Register background service
    services.AddHostedService<IngestBackgroundService>();

    // Register pipeline components (all singleton for efficiency)
    services.AddSingleton<IDocumentChunker, 
        ParagraphDocumentChunker>();
    
    services.AddSingleton<IDocumentIngest, 
        DocumentIngest>();
    
    services.AddSingleton<IContextGenerator, 
        ContextGenerator>();
    
    services.AddSingleton<IEmbeddingGenerator, 
        EmbeddingGenerator>();

    return services;
}
```

---

## Configuration

**File**: `/Pixelbadger.ContextualRetrieval.Api/appsettings.json`

```json
{
  "Azure": {
    "Storage": {
      "ConnectionString": "DefaultEndpointsProtocol=https;AccountName=...;"
    }
  },
  "OpenAI": {
    "ApiKey": "sk-...",
    "ChatModel": "gpt-5-nano",
    "EmbeddingModel": "text-embedding-3-large"
  },
  "Database": {
    "ConnectionString": "Data Source=C:/temp/vectorstore.db"
  }
}
```

---

## Project Files

### Application Layer
**File**: `/PixelBadger.ContextualRetrieval.Application/PixelBadger.ContextualRetrieval.Application.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="MediatR" Version="12.5.0" />
    <PackageReference Include="Microsoft.Extensions.Hosting.Abstractions" 
        Version="9.0.5" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="../PixelBadger.ContextualRetrieval.Domain/..." />
  </ItemGroup>
</Project>
```

### Infrastructure Layer
**File**: `/PixelBadger.ContextualRetrieval.Infrastructure/PixelBadger.ContextualRetrieval.Infrastructure.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Azure.Storage.Blobs" Version="12.25.0" />
    <PackageReference Include="Microsoft.SemanticKernel" Version="1.62.0" />
    <PackageReference Include="Microsoft.SemanticKernel.Connectors.OpenAI" 
        Version="1.62.0" />
    <PackageReference Include="Microsoft.SemanticKernel.Connectors.SqliteVec" 
        Version="1.62.0-preview" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="../PixelBadger.ContextualRetrieval.Domain/..." />
  </ItemGroup>
</Project>
```

---

## Key Takeaways

1. **Fast API Response**: IngestRequestHandler immediately returns after queuing
2. **Async Processing**: IngestBackgroundService processes in background every 5 seconds
3. **Pipeline Orchestration**: DocumentIngest coordinates chunking → context → embeddings → storage
4. **Contextual Enrichment**: ContextGenerator adds LLM-generated context to each chunk
5. **Vector Storage**: SqliteDocumentChunkRepository stores with cosine distance similarity
6. **Semantic Kernel**: Integrates OpenAI for both chat (context) and embeddings
7. **Scalable Queue**: Azure Blob Storage used as simple but scalable queue
8. **Singleton Services**: All components registered as singletons for efficiency

