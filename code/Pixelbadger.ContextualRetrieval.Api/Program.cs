using PixelBadger.ContextualRetrieval.Application;
using PixelBadger.ContextualRetrieval.Domain.Data;
using PixelBadger.ContextualRetrieval.Infrastructure;

#pragma warning disable SKEXP0001 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
#pragma warning disable SKEXP0010

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Configure MCP Server
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

WebApplication app = builder.Build();

// Initialize vector store
using (IServiceScope scope = app.Services.CreateScope())
{
    IDocumentChunkRepository vectorStore = scope.ServiceProvider.GetRequiredService<IDocumentChunkRepository>();
    await vectorStore.InitializeAsync();
}

// Configure the HTTP request pipeline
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