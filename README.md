# Pixelbadger.ContextualRetrieval

An implementation of [Anthropic's Contextual Retrieval](https://www.anthropic.com/news/contextual-retrieval) RAG methodology.

Built using the [Semantic Kernel](https://learn.microsoft.com/en-gb/semantic-kernel/overview/) framework, we use OpenAI's text-embeddings-3-large model for vectorization, and GPT-5-nano for chunk contextualization.

Chunks, generated context and embedding vectors are stored in a SQLite database. Cosine similarity search is provided via the [sqlite-vec extension](https://github.com/asg017/sqlite-vec).

### API 

The API provides both ingest and search endpoints. Use Swagger to explore.

### MCP Server

A remote MCP server is exposed by the API service at the `/mcp` endpoint. This exposes search capability to MCP clients.

## Getting Started

### Prerequisites

* Access to an Azure Storage account or emulator
* OpenAI API key

### Running the API

Configure the following settings, then run or debug the API project. Use the `/ingest` API endpoint to ingest text content. The `/mcp` MCP server is the quickest way to integrate contextual retrieval into existing AI chat workflows.

* Azure:Storage:ConnectionString - The connection string to your Azure Storage account or emulator.
* OpenAI:ApiKey - Your OpenAI API key.
* OpenAI:ChatModel - The model to use for context generation. Recommend "gpt-5-nano".
* OpenAI:EmbeddingModel - The model to use for embedding generation. Recommend "text-embedding-3-large".
* Database:ConnectionString - A SQLite connection string e.g. "Data Source=C:/temp/vectorstore.db"